using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using NorthwindIntegral.Security;

namespace NorthwindIntegral.TagHelpers;

[HtmlTargetElement(Attributes = "nw-permission")]
public sealed class PermissionTagHelper : TagHelper
{
    [HtmlAttributeName("nw-permission")]
    public ModuleOperation Operation { get; set; }

    [HtmlAttributeName("nw-module")]
    public string? Module { get; set; }

    [HtmlAttributeNotBound, ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.Attributes.RemoveAll("nw-permission");
        output.Attributes.RemoveAll("nw-module");
        var module = Module ?? ViewContext.RouteData.Values["controller"]?.ToString() ?? "";
        if (!ModulePermissions.Allows(ViewContext.HttpContext.User, module, Operation)) output.SuppressOutput();
    }
}
