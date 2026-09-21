namespace DelMedHjertet.Application.Login;

public static class ReturnUrlRules
{
    public const string Home = "/";

    // Only a path on our own site is allowed. Anything else goes to the front page.
    public static string LocalOrHome(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl.Any(char.IsControl))
            return Home;

        var isLocalPath = returnUrl[0] == '/'
            && (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'));

        return isLocalPath ? returnUrl : Home;
    }
}
