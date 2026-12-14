/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using DS4Windows;
using DS4WinWPF.DS4Forms.ViewModels;
using System;
using System.Windows;

namespace DS4WinWPF.DS4Forms
{
    public partial class FirstLaunchUtilWindow : Window
    {
        private readonly FirstLauchUtilViewModel preferences;
        private readonly ControlServiceDeviceOptions target;
        public bool Completed { get; private set; }

        public FirstLaunchUtilWindow(ControlServiceDeviceOptions serviceDeviceOpts,
            bool useRecommendedDefaults = false)
        {
            InitializeComponent();
            NexusDialogChrome.SetEnabled(this,true);
            target = serviceDeviceOpts;
            preferences = new FirstLauchUtilViewModel(target, useRecommendedDefaults);
            DataContext = preferences;
            previewVersionText.Text = NexusIdentity.DisplayVersion;
            settingsPathText.Text = Global.appdatapath;
            MaxHeight = SystemParameters.WorkArea.Height;
            MaxWidth = SystemParameters.WorkArea.Width;
        }

        private void Continue_Click(object sender, RoutedEventArgs e)
        {
            if (!preferences.CanContinue) return;
            preferences.ApplyTo(target);
            Completed = true;
            DialogResult = true;
        }

        private void Exit_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    }
}
