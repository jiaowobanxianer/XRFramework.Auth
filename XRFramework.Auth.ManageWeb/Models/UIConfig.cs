namespace XRFramework.Auth.ManageWeb.Models
{
    public class UIConfig
    {
        public string SystemName { get; set; } = "XRFramework";
        public string SubTitle { get; set; } = "管理后台";
        public string Company { get; set; } = "Default Company";
        public bool ShowFooter { get; set; } = true;
        public string FooterText { get; set; } = "© 2026 XRFramework";

        // 布局配置
        public string MaxPageWidth { get; set; } = "ExtraLarge"; // 可选: Large, ExtraLarge, false
    }
}