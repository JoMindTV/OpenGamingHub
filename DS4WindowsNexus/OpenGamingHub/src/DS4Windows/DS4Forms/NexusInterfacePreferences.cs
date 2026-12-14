// Nexus modifications © EmuCores 2026. SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using DS4Windows;
namespace DS4WinWPF.DS4Forms;
internal static class NexusInterfacePreferences
{
    internal static bool Compact { get; private set; }
    internal static void Load()
    {
        try { Compact = JsonSerializer.Deserialize<bool>(File.ReadAllText(Path.Combine(Global.appdatapath,"nexus-interface.json"))); } catch { Compact=false; }
        Apply();
    }
    internal static void Set(bool compact)
    {
        string path=Path.Combine(Global.appdatapath,"nexus-interface.json");
        File.WriteAllText(path+".tmp",JsonSerializer.Serialize(compact)); File.Move(path+".tmp",path,true);
        Compact=compact; Apply();
    }
    static void Apply()
    {
        Application.Current.Resources["NexusCardPadding"]=new Thickness(Compact?12:18);
        Application.Current.Resources["NexusCardMargin"]=new Thickness(0,0,0,Compact?8:14);
    }
}
