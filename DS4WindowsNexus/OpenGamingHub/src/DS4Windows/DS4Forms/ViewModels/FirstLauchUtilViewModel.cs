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
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DS4WinWPF.DS4Forms.ViewModels
{
    // Draft preferences: closing the welcome window must not change live settings.
    public class FirstLauchUtilViewModel : INotifyPropertyChanged
    {
        private bool enableDS4, enableDualSense, enableSwitchPro, enableJoyCon, enableDS3;
        public bool EnableDS4 { get => enableDS4; set => Set(ref enableDS4, value); }
        public bool EnableDualSense { get => enableDualSense; set => Set(ref enableDualSense, value); }
        public bool EnableSwitchPro { get => enableSwitchPro; set => Set(ref enableSwitchPro, value); }
        public bool EnableJoyCon { get => enableJoyCon; set => Set(ref enableJoyCon, value); }
        public bool EnableDS3 { get => enableDS3; set => Set(ref enableDS3, value); }
        public bool CanContinue => EnableDS4 || EnableDualSense || EnableSwitchPro || EnableJoyCon || EnableDS3;
        public event PropertyChangedEventHandler PropertyChanged;

        public FirstLauchUtilViewModel(ControlServiceDeviceOptions options, bool useRecommendedDefaults = false)
        {
            enableDS4 = useRecommendedDefaults || options.DS4DeviceOpts.Enabled;
            enableDualSense = useRecommendedDefaults || options.DualSenseOpts.Enabled;
            enableSwitchPro = options.SwitchProDeviceOpts.Enabled;
            enableJoyCon = options.JoyConDeviceOpts.Enabled;
            enableDS3 = options.DS3DeviceOpts.Enabled;
        }

        public void ApplyTo(ControlServiceDeviceOptions options)
        {
            options.DS4DeviceOpts.Enabled = EnableDS4;
            options.DualSenseOpts.Enabled = EnableDualSense;
            options.SwitchProDeviceOpts.Enabled = EnableSwitchPro;
            options.JoyConDeviceOpts.Enabled = EnableJoyCon;
            options.DS3DeviceOpts.Enabled = EnableDS3;
        }

        private void Set(ref bool field, bool value, [CallerMemberName] string name = null)
        {
            if (field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanContinue)));
        }
    }
}
