using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;

namespace SmartformQR.Modern;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            string legacy = Path.Combine(AppContext.BaseDirectory, "legacy");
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
            Application.Run(form);
        }
        catch (Exception ex)
        {
            // No QR payload or customer data is logged.
            MessageBox.Show("Pembaruan UI tidak dapat dimulai / UI update could not start.\n" +
                ex.GetBaseException().GetType().Name + ": " + ex.GetBaseException().Message,
                "SmartformQR", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
