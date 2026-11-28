using System.Reflection;

[assembly: AssemblyTitle(AppInfo.Description)]
[assembly: AssemblyProduct(AppInfo.ProductName)]
[assembly: AssemblyDescription(AppInfo.Description)]
[assembly: AssemblyCompany(AppInfo.Publisher)]
[assembly: AssemblyCopyright("Copyright © 2026 PaytonN131")]
[assembly: AssemblyVersion(AppInfo.Version)]
[assembly: AssemblyFileVersion(AppInfo.Version)]
[assembly: AssemblyInformationalVersion(AppInfo.DisplayVersion)]
[assembly: AssemblyMetadata("RepositoryUrl", AppInfo.Repository)]

static class AppInfo {
    public const string ProductName = "VN All-in-One";
    public const string DisplayName = "Nitidez VN";
    public const string Version = "4.7.0.0";
    public const string DisplayVersion = "4.7.0";
    public const string Publisher = "PaytonN131";
    public const string Description = "Filtros de imagen, capturas y clips para novelas visuales";
    public const string Repository = "https://github.com/PaytonN131/VN-All-in-One";
}
