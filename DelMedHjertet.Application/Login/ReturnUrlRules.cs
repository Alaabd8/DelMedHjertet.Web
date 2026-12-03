namespace DelMedHjertet.Application.Login;

public static class ReturnUrlRules
{
    public const string Home = "/";

    // Kun en sti på vores eget site er tilladt. Alt andet sender brugeren til forsiden (open redirect).
    public static string LocalOrHome(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || returnUrl.Any(char.IsControl))
            return Home;

        var isLocalPath = returnUrl[0] == '/'
            && (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'));

        return isLocalPath ? returnUrl : Home;
    }
}
