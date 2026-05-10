namespace WirelessMicPC;

static class Program
{
    /// <summary>
    /// 应用程序主入口点
    /// </summary>
    [STAThread]
    static void Main()
    {
        // 配置高 DPI 支持（WinForms .NET 8 标准写法）
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
