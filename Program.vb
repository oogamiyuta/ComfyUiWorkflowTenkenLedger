
Imports System
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Windows.Forms
Imports ComfyUiWorkflowTenkenLedger.UI

Module Program
    <STAThread>
    Function Main(args As String()) As Integer
        If args.Length > 0 AndAlso args(0) = "--selftest" Then
            Return ComfyUiWorkflowTenkenLedger.SelfTest.SelfTestRunner.Run()
        End If
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Dim form As New MainForm()
        If args.Length > 1 AndAlso args(0) = "--screenshot" Then
            form.LoadDemo()
            form.Show()
            Application.DoEvents()
            System.Threading.Thread.Sleep(600)
            Application.DoEvents()
            Using bmp As New Bitmap(form.Width, form.Height)
                form.DrawToBitmap(bmp, New Rectangle(0, 0, form.Width, form.Height))
                bmp.Save(args(1), ImageFormat.Png)
            End Using
            form.Close()
            Return 0
        End If
        Application.Run(form)
        Return 0
    End Function
End Module
