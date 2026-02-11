namespace XRFramework.Auth.ManageWeb.Models
{
    public class UIConfig
    {
        public string SystemName { get; init; } = "XRFramework";
        public string SubTitle { get; init; } = "管理后台";
        public string Company { get; init; } = "Default Company";
        public bool ShowFooter { get; init; } = true;
        public string FooterText { get; init; } = "© 2026 XRFramework";

        // 布局配置
        public string MaxPageWidth { get; init; } = "ExtraLarge"; // 可选: Large, ExtraLarge, false
    }
}