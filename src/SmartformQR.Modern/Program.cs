using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace SmartformQR.Modern;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            if (args.Contains("--layout-smoke"))
            {
                LayoutSmoke.Run();
                return 0;
            }
            string legacy = AppContext.BaseDirectory;
            string original = Path.Combine(legacy, "SmartformQR.dll");
            if (!File.Exists(original)) throw new FileNotFoundException("Original SmartformQR.dll not found.", original);
            var resolver = new AssemblyDependencyResolver(original);
            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                string? path = resolver.ResolveAssemblyToPath(name);
                string fallback = Path.Combine(legacy, name.Name + ".dll");
                if (path is not null && File.Exists(path)) return context.LoadFromAssemblyPath(path);
                return File.Exists(fallback) ? context.LoadFromAssemblyPath(fallback) : null;
            };
            AssemblyLoadContext.Default.ResolvingUnmanagedDll += (assembly, name) =>
            {
                string? path = resolver.ResolveUnmanagedDllToPath(name);
                if (path is not null && NativeLibrary.TryLoad(path, out nint handle)) return handle;
                string fallback = Path.Combine(legacy, Path.GetFileName(name));
                if (!Path.HasExtension(fallback)) fallback += ".dll";
                return File.Exists(fallback) && NativeLibrary.TryLoad(fallback, out nint h) ? h : nint.Zero;
            };
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(original);
            var type = assembly.GetType("SmartformQR.Desktop.MainForm", throwOnError: true)!;
            using var form = (Form)(Activator.CreateInstance(type, nonPublic: true)
                ?? throw new InvalidOperationException("Cannot initialize original MainForm."));
            ModernUi.Apply(form);
            if (args.Contains("--ui-smoke"))
            {
                form.Show();
                Application.DoEvents();
                using var dialog = new Base64Dialog("SGVsbG8=");
                dialog.Show(form);
                Application.DoEvents();
                dialog.Close();
                form.Close();
                return 0;
            }
            Application.Run(form);
            return 0;
        }
        catch (Exception ex)
        {
            if (args.Contains("--ui-smoke") || args.Contains("--layout-smoke"))
            {
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "ui-smoke-error.txt"), ex.ToString());
                return 1;
            }
            // No QR payload or customer data is logged.
            MessageBox.Show("Pembaruan UI tidak dapat dimulai / UI update could not start.\n" +
                ex.GetBaseException().GetType().Name + ": " + ex.GetBaseException().Message,
                "SmartformQR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
