using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using DS4Windows;

try
{
    if(args.Length<2)throw new ArgumentException("Commands: verify PACKAGE | apply PACKAGE INSTALL_FOLDER WAIT_PID [restart] | rollback INSTALL_FOLDER BACKUP WAIT_PID [restart] | pack PUBLISH_FOLDER OUTPUT VERSION SIGNER_THUMBPRINT");
    if(args[0]=="pack")
    {
        if(args.Length!=5)throw new ArgumentException("pack requires publish folder, output path, version and signer thumbprint.");
        using var store=new X509Store(StoreName.My,StoreLocation.CurrentUser);store.Open(OpenFlags.ReadOnly);
        var cert=store.Certificates.Find(X509FindType.FindByThumbprint,args[4],false).OfType<X509Certificate2>().SingleOrDefault(c=>c.HasPrivateKey)??throw new InvalidOperationException("Signing certificate with private key is not available.");
        using var rsa=cert.GetRSAPrivateKey()??throw new InvalidOperationException("An RSA signing certificate is required.");
        string root=Path.GetFullPath(args[1]);var paths=Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).OrderBy(s=>s,StringComparer.Ordinal).ToArray();
        var files=paths.Select(p=>new NexusReleaseFile(Path.GetRelativePath(root,p).Replace('\\','/'),new FileInfo(p).Length,NexusReleaseTools.Hash(p))).ToArray();foreach(var f in files)NexusReleaseTools.SafePath(f.Path);
        byte[] json=JsonSerializer.SerializeToUtf8Bytes(new NexusReleaseManifest(NexusReleaseTools.Product,args[3],files));
        string temp=args[2]+".tmp";
        try
        {
            using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create))
            {
                using(var s=zip.CreateEntry("nexus-manifest.json").Open())s.Write(json);
                using(var s=zip.CreateEntry("nexus-manifest.sig").Open())s.Write(rsa.SignData(json,HashAlgorithmName.SHA256,RSASignaturePadding.Pss));
                foreach(var f in files)zip.CreateEntryFromFile(Path.Combine(root,f.Path.Replace('/',Path.DirectorySeparatorChar)),"payload/"+f.Path);
            }
            NexusReleaseTools.Verify(temp,NexusReleaseTrust.PublicKey);File.Move(temp,args[2],true);
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
        Console.WriteLine("Signed package created and verified.");return 0;
    }
    if(args[0]=="verify"){var result=NexusReleaseTools.Verify(args[1],NexusReleaseTrust.PublicKey);Console.WriteLine("Publisher and payload verified: "+result.Manifest.Version);return 0;}
    if(args.Length<4)throw new ArgumentException("Install and rollback require the target folder and Nexus process ID (0 for a stopped installation).");
    int pid=int.Parse(args[3]);
    if(pid>0){try{using var process=Process.GetProcessById(pid);if(!process.WaitForExit(45000))throw new IOException("Nexus is still open. No update was applied. Close it and retry.");}catch(ArgumentException){}}
    string install=args[0]=="apply"?args[2]:args[1];
    if(OperatingSystem.IsWindows())
    {
        string registered=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\EmuCores\Nexus","InstallPath",null) as string;
        if(registered!=null && string.Equals(Path.GetFullPath(registered).TrimEnd(Path.DirectorySeparatorChar),Path.GetFullPath(install).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Use a signed Nexus MSI for this Windows Installer-managed copy.");
    }
    if(args[0]=="apply")
    {
        string stage=Path.Combine(Path.GetTempPath(),"Nexus-stage-"+Guid.NewGuid().ToString("N"));
        try
        {
            var package=NexusReleaseTools.Verify(args[1],NexusReleaseTrust.PublicKey,stage);
            string marker=Path.Combine(install,"DS4Windows.release");
            if(File.Exists(marker))
            {
                string current=File.ReadAllText(marker).Trim();
                if(!current.StartsWith("Nexus ",StringComparison.Ordinal) || !NexusReleaseTools.IsNewer(package.Manifest.Version,current[6..]))throw new InvalidOperationException("Choose a newer Nexus release. Use Rollback to return to a previous installed version.");
            }
            string backup=NexusReleaseTools.Apply(package,install);Console.WriteLine("Update complete. Rollback backup: "+backup);
        }
        finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
    else if(args[0]=="rollback"){NexusReleaseTools.Rollback(install,args[2]);Console.WriteLine("Previous files restored.");}
    else throw new ArgumentException("Unknown command.");
    if(args.Length>4 && args[4]=="restart")Process.Start(new ProcessStartInfo(Path.Combine(install,"DS4Windows.exe")){UseShellExecute=true,WorkingDirectory=install});
    return 0;
}
catch(Exception error)
{
    Console.Error.WriteLine(error.Message);
    string log=Path.Combine(Path.GetTempPath(),"Nexus-update-error-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt");
    try{File.WriteAllText(log,error.ToString());Console.Error.WriteLine("Details: "+log);}catch{}
    return 1;
}
