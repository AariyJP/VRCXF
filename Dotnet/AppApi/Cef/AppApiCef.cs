using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CefSharp;
using Microsoft.Toolkit.Uwp.Notifications;
using Microsoft.Win32;
using NLog;
using Windows.Services.Store;

namespace VRCX
{
    public partial class AppApiCef : AppApi
    {
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Shows the developer tools for the main browser window.
        /// </summary>
        public override void ShowDevTools()
        {
            MainForm.Instance.Browser.ShowDevTools();
        }

        public override void SetVR(bool active, bool hmdOverlay, bool wristOverlay, bool menuButton, int overlayHand)
        {
            var updateVars = new OverlayVars
            {
                Active = active,
                HmdOverlay = hmdOverlay,
                WristOverlay = wristOverlay,
                MenuButton = menuButton,
                OverlayHand = overlayHand
            };
            OverlayServer.Instance.UpdateVars(updateVars);
        }

        public override void SetZoom(double zoomLevel)
        {
            MainForm.Instance.Browser.SetZoomLevel(zoomLevel);
        }

        public override async Task<double> GetZoom()
        {
            return await MainForm.Instance.Browser.GetZoomLevelAsync();
        }

        public override void DesktopNotification(string BoldText, string Text = "", string Image = "")
        {
            try
            {
                ToastContentBuilder builder = new ToastContentBuilder();

                if (Uri.TryCreate(Image, UriKind.Absolute, out Uri uri))
                    builder.AddAppLogoOverride(uri);

                if (!string.IsNullOrEmpty(BoldText))
                    builder.AddText(BoldText);

                if (!string.IsNullOrEmpty(Text))
                    builder.AddText(Text);

                builder.Show();
            }
            catch (System.AccessViolationException ex)
            {
                logger.Warn(ex, "Unable to send desktop notification");
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Unknown error when sending desktop notification");
            }
        }

        public override void RestartApplication(bool isUpgrade)
        {
            var args = new List<string>();

            if (isUpgrade)
                args.Add(StartupArgs.VrcxLaunchArguments.IsUpgradePrefix);

            if (StartupArgs.LaunchArguments.IsDebug)
                args.Add(StartupArgs.VrcxLaunchArguments.IsDebugPrefix);

            if (!string.IsNullOrWhiteSpace(StartupArgs.LaunchArguments.ConfigDirectory))
                args.Add($"{StartupArgs.VrcxLaunchArguments.ConfigDirectoryPrefix}={StartupArgs.LaunchArguments.ConfigDirectory}");

            if (!string.IsNullOrWhiteSpace(StartupArgs.LaunchArguments.ProxyUrl))
                args.Add($"{StartupArgs.VrcxLaunchArguments.ProxyUrlPrefix}={StartupArgs.LaunchArguments.ProxyUrl}");

            var vrcxProcess = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = Path.Join(Program.BaseDirectory, "VRCX.exe"),
                    Arguments = string.Join(' ', args),
                    UseShellExecute = true,
                    WorkingDirectory = Program.BaseDirectory
                }
            };
            vrcxProcess.Start();
            Environment.Exit(0);
        }

        public override bool CheckForUpdateExe()
        {
            return File.Exists(Path.Join(Program.AppDataDirectory, "update.exe"));
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder packageFullName);

        public bool IsPackaged()
        {
            var length = 0;
            return GetCurrentPackageFullName(ref length, null) != 15700;
        }

        public async Task<bool> CheckMicrosoftStoreUpdate()
        {
            try
            {
                var updates = await StoreContext.GetDefault().GetAppAndOptionalStorePackageUpdatesAsync();
                return updates.Count > 0;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to check Microsoft Store update");
                return false;
            }
        }

        public async Task<bool> InstallMicrosoftStoreUpdate()
        {
            try
            {
                var context = StoreContext.GetDefault();
                var updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();
                if (updates.Count == 0)
                    return false;
                var operation = MainForm.Instance.Invoke(() =>
                {
                    WinRT.Interop.InitializeWithWindow.Initialize(context, MainForm.Instance.Handle);
                    return context.RequestDownloadAndInstallStorePackageUpdatesAsync(updates);
                });
                var result = await operation;
                return result.OverallState == StorePackageUpdateState.Completed;
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to install Microsoft Store update");
                return false;
            }
        }

        public override void ExecuteVrOverlayFunction(string function, string json)
        {
            var message = new OverlayMessage
            {
                Type = OverlayMessageType.JsFunctionCall,
                FunctionName = function,
                Data = json
            };
            OverlayServer.Instance.SendMessage(message);
        }

        public override void FocusWindow()
        {
            MainForm.Instance.Invoke(new Action(() => { MainForm.Instance.Focus_Window(); }));
        }

        public override void FocusPopupWindow(string name)
        {
            CefCustomLifeSpanHandler.FocusPopup(name);
        }

        public override void ChangeTheme(int value)
        {
            WinformThemer.SetGlobalTheme(value);
        }

        public override void DoFunny()
        {
            WinformThemer.DoFunny();
        }

        public override string GetClipboard()
        {
            var clipboard = string.Empty;
            var thread = new Thread(() => clipboard = Clipboard.GetText());
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            return clipboard;
        }

        public void SetClipboardText(string text)
        {
            MainForm.Instance.Invoke(new Action(() => Clipboard.SetDataObject(text, true, 5, 50)));
        }

        public void SetClipboardImage(string base64)
        {
            using var stream = new MemoryStream(Convert.FromBase64String(base64));
            using var image = Image.FromStream(stream, false, true);
            using var bitmap = new Bitmap(image);
            MainForm.Instance.Invoke(new Action(() =>
            {
                var data = new DataObject();
                data.SetImage(bitmap);
                Clipboard.SetDataObject(data, true, 5, 50);
            }));
        }

        public override void SetStartup(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
                if (key == null)
                {
                    logger.Warn("Failed to open startup registry key");
                    return;
                }

                if (enabled)
                {
                    var path = Application.ExecutablePath;
                    key.SetValue("VRCX", $"\"{path}\" --startup");
                }
                else
                {
                    key.DeleteValue("VRCX", false);
                }
            }
            catch (Exception e)
            {
                logger.Warn(e, "Failed to set startup");
            }
        }

        public override void CopyImageToClipboard(string path)
        {
            if (!File.Exists(path) ||
                (!path.EndsWith(".png") &&
                 !path.EndsWith(".jpg") &&
                 !path.EndsWith(".jpeg") &&
                 !path.EndsWith(".gif") &&
                 !path.EndsWith(".bmp") &&
                 !path.EndsWith(".webp")))
                return;

            MainForm.Instance.BeginInvoke(new MethodInvoker(() =>
            {
                var image = Image.FromFile(path);
                // Clipboard.SetImage(image);
                var data = new DataObject();
                data.SetData(DataFormats.Bitmap, image);
                data.SetFileDropList(new StringCollection { path });
                Clipboard.SetDataObject(data, true);
            }));
        }

        public override void FlashWindow()
        {
            MainForm.Instance.BeginInvoke(new MethodInvoker(() => { WinformThemer.Flash(MainForm.Instance); }));
        }

        public override void SetUserAgent()
        {
            using var client = MainForm.Instance.Browser.GetDevToolsClient();
            _ = client.Network.SetUserAgentOverrideAsync(Program.Version);
        }

        public override void SetTrayIconNotification(bool notify)
        {
            MainForm.Instance.BeginInvoke(new MethodInvoker(() => { MainForm.Instance.SetTrayIconNotification(notify); }));
        }

        public override void OpenCalendarFile(string icsContent)
        {
            // validate content
            if (!icsContent.StartsWith("BEGIN:VCALENDAR") ||
                !icsContent.EndsWith("END:VCALENDAR"))
                throw new Exception("Invalid calendar file");

            try
            {
                var tempPath = Path.Combine(Program.AppDataDirectory, "event.ics");
                File.WriteAllText(tempPath, icsContent);
                Process.Start(new ProcessStartInfo
                {
                    FileName = tempPath,
                    UseShellExecute = true
                })?.Dispose();
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Failed to open calendar file");
            }
        }
    }
}
