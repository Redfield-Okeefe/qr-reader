using System;
using System.IO;
using System.Windows.Forms;
namespace Aosf.QrReader.Desktop
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            try{
                using(var form=new MainForm()){
                    if(Array.IndexOf(args,"--ui-smoke")>=0){form.Show();Application.DoEvents();form.Width=800;form.Height=600;form.PerformLayout();Application.DoEvents();form.Close();return 0;}
                    Application.Run(form);return 0;
                }
            }catch(Exception ex){
                if(Array.IndexOf(args,"--ui-smoke")>=0){File.WriteAllText("ui-smoke-error.txt",ex.GetType().Name);return 1;}
                MessageBox.Show("Aplikasi gagal dimulai / Application failed to start.\n"+ex.GetType().Name,"AOSF QR Reader",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;
            }
        }
    }
}
