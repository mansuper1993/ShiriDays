using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows;

namespace Shiri
{
    // A normal, visible Windows shortcut for the signed-in user. Neither the date book
    // nor imported backups can request a startup program or supply an executable path.
    internal sealed class StartupSettings
    {
        internal const string Argument = "--startup";
        internal const string LinkName = Program.AppName + ".lnk";
        const string Description = "拾日 · 登录 Windows 时启动";
        readonly string preference, executable, directory;
        internal bool Enabled { get; private set; }
        internal bool ToTray { get; private set; }
        internal string Error { get; private set; }
        internal string Shortcut { get { return Path.Combine(directory, LinkName); } }

        // UI previews and integration tests do not touch the Windows Startup folder.
        internal StartupSettings() { Enabled = ToTray = true; }
        internal StartupSettings(string file, string program, string folder) : this()
        {
            preference = Path.GetFullPath(file) + ".startup";
            executable = Path.GetFullPath(program);
            directory = folder;
        }

        internal static StartupSettings ForCurrentUser(string file)
        {
            string folder = Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify);
            return new StartupSettings(file, Assembly.GetExecutingAssembly().Location, folder);
        }

        internal static bool FromLogin(string[] args)
        {
            return args != null && args.Length == 1 && String.Equals(args[0], Argument, StringComparison.OrdinalIgnoreCase);
        }

        internal void Initialize()
        {
            if (preference == null) return;
            Enabled = false;
            Error = null;
            try
            {
                bool firstRun = !File.Exists(preference);
                if (!firstRun)
                {
                    if (new FileInfo(preference).Length > 64) throw new InvalidDataException("开机自启偏好文件异常，请在设置中重新选择。");
                    string[] data = File.ReadAllLines(preference, Encoding.UTF8);
                    if (data.Length != 2 || (data[0] != "on" && data[0] != "off") ||
                        (data[1] != "tray" && data[1] != "window"))
                        throw new InvalidDataException("无法读取自启偏好，请在设置中重新选择。");
                    ToTray = data[1] == "tray";
                    if (data[0] == "off") return;
                }
                CheckDirectory();
                // An external removal is an opt-out. Only the very first run may
                // create a missing shortcut without a specific click in Settings.
                if (!firstRun && !File.Exists(Shortcut))
                {
                    SavePreference(false, ToTray);
                    return;
                }
                Enabled = !firstRun;
                Apply(true, ToTray);
            }
            catch (Exception ex) { Enabled = false; Error = ex.Message; }
        }

        void CheckDirectory()
        {
            if (String.IsNullOrWhiteSpace(directory) || !Path.IsPathRooted(directory))
                throw new IOException("找不到当前用户的 Windows 启动文件夹。");
        }

        void SavePreference(bool enabled, bool tray)
        {
            byte[] value = Encoding.UTF8.GetBytes((enabled ? "on" : "off") + "\n" + (tray ? "tray" : "window"));
            CoverStore.SafeWrite(preference, stream => stream.Write(value, 0, value.Length));
        }

        // Validate our own marker and command line before replacing or removing a shortcut.
        internal static string TargetOf(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || new FileInfo(path).Length > 1024 * 1024)
                throw new IOException("启动文件夹中已有同名文件，已保留原文件。");
            var link = (IShellLinkW)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(path, 0);
                var description = new StringBuilder(1024);
                var arguments = new StringBuilder(1024);
                var target = new StringBuilder(32768);
                link.GetDescription(description, description.Capacity);
                link.GetArguments(arguments, arguments.Capacity);
                if (description.ToString() != Description || arguments.ToString() != Argument)
                    throw new IOException("启动文件夹中已有其他「拾日」快捷方式。请先检查该文件，拾日不会替换它。");
                link.GetPath(target, target.Capacity, IntPtr.Zero, 4);
                return target.ToString();
            }
            finally { Marshal.FinalReleaseComObject(link); }
        }

        void WriteLink(bool replace)
        {
            if (!File.Exists(executable)) throw new FileNotFoundException("找不到拾日程序，请从保存位置重新打开。");
            Directory.CreateDirectory(directory);
            string scratch = Path.Combine(directory, ".shiri-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                var link = (IShellLinkW)new ShellLink();
                try
                {
                    link.SetPath(executable);
                    link.SetArguments(Argument);
                    link.SetWorkingDirectory(Path.GetDirectoryName(executable));
                    link.SetDescription(Description);
                    ((IPersistFile)link).Save(scratch, true);
                }
                finally { Marshal.FinalReleaseComObject(link); }
                if (!String.Equals(TargetOf(scratch), executable, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("快捷方式指向的程序路径不正确，请检查安装位置。");
                if (replace) File.Replace(scratch, Shortcut, null);
                else File.Move(scratch, Shortcut);
            }
            finally { if (File.Exists(scratch)) File.Delete(scratch); }
        }

        internal void Apply(bool enabled, bool toTray)
        {
            if (preference != null)
            {
                CheckDirectory();
                bool exists = File.Exists(Shortcut);
                string oldTarget = exists ? TargetOf(Shortcut) : null;
                bool modify = enabled ? !String.Equals(oldTarget, executable, StringComparison.OrdinalIgnoreCase) : exists;
                bool save = !File.Exists(preference) || Enabled != enabled || ToTray != toTray || Error != null;
                byte[] prior = modify && exists ? File.ReadAllBytes(Shortcut) : null;
                if (modify)
                {
                    if (enabled) WriteLink(exists);
                    else File.Delete(Shortcut);
                }
                try
                {
                    if (save) SavePreference(enabled, toTray);
                }
                catch
                {
                    if (modify)
                    {
                        if (prior != null) CoverStore.SafeWrite(Shortcut, s => s.Write(prior, 0, prior.Length));
                        else if (File.Exists(Shortcut)) File.Delete(Shortcut);
                    }
                    throw;
                }
            }
            Enabled = enabled;
            ToTray = toTray;
            Error = null;
        }

        // IShellLinkW vtable order from shobjidl_core.h. IPersistFile loads and saves .lnk files.
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int length, IntPtr info, uint flags);
            void GetIDList(out IntPtr id);
            void SetIDList(IntPtr id);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int length);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string value);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int length);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string value);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int length);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string value);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int cmd);
            void SetShowCmd(int cmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder value, int length, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string value, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string value, uint reserved);
            void Resolve(IntPtr owner, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string value);
        }
    }

    public partial class MainWindow
    {
        internal StartupSettings startup = new StartupSettings();
        internal bool SaveStartup(Window owner, bool enabled, bool toTray)
        {
            if (startup.Enabled == enabled && startup.ToTray == toTray) return true;
            try { startup.Apply(enabled, toTray); return true; }
            catch (Exception ex)
            {
                if (!testing) Notice.Warn(owner, "开机自启未能更改", "请检查 Windows 启动文件夹和拾日数据目录的写入权限。", ex.Message);
                return false;
            }
        }
    }
}
