using System.Net;
using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Runtime.Internal;
using QRCoder;

namespace CognitoClient;

public class AuthenticationHandler
{
    private readonly AmazonCognitoIdentityProviderClient cognitoService;
    private readonly string clientId;

    public AuthenticationHandler()
    {
        var region = Amazon.RegionEndpoint.GetBySystemName("us-east-1");
        cognitoService = new AmazonCognitoIdentityProviderClient(region);
        clientId = "2a2pvrc09krtj2k6hkns3odoee";
    }

    public async Task<bool> Authenticate()
    {
        Console.Write("Please enter your username: ");
        String username = Console.ReadLine() ?? "";

        Console.Write("Please enter your password: ");
        String password = Console.ReadLine() ?? "";

        var authParameters = new Dictionary<string, string>();
        authParameters.Add("USERNAME", username);
        authParameters.Add("PASSWORD", password);

        var authRequest = new InitiateAuthRequest
        {
            ClientId = clientId,
            AuthParameters = authParameters,
            AuthFlow = AuthFlowType.USER_PASSWORD_AUTH,
        };

        // String session = null;

        InitiateAuthResponse? initiateAuthResponse = null;
        try
        {
            initiateAuthResponse = await cognitoService.InitiateAuthAsync(authRequest);
            // session = initiateAuthResponse.Session;
            Console.WriteLine($"Result Challenge is : {initiateAuthResponse.ChallengeName}");
            Console.WriteLine($"Result Challenge is : {initiateAuthResponse}");
        }
        catch (NotAuthorizedException e)
        {
            Console.WriteLine($"Error: {e.Message}");
        }

        if (initiateAuthResponse == null)
        {
            return false;
        }

        bool mfaSetupRequired = true;
        if (initiateAuthResponse.ChallengeName == ChallengeNameType.NEW_PASSWORD_REQUIRED)
        {
            var success = false;
            while (!success)
            {
                var newPasswordResponse = await SetNewPassword(initiateAuthResponse.Session, username);
                success = newPasswordResponse.HttpStatusCode == HttpStatusCode.OK;
            }

            if (success)
            {
                return await Authenticate();
            }
        }
        else if (initiateAuthResponse.ChallengeName == ChallengeNameType.SOFTWARE_TOKEN_MFA)
        {
            mfaSetupRequired = false;
            
            var success = false;
            while (!success)
            {
                success = await AuthenticateWithMfa(initiateAuthResponse.Session, username);
            }
        }
        else
        {
            Console.WriteLine($"Unknown challenge: {initiateAuthResponse.ChallengeName}");
            return false;
        }


        // TODO: handle other challenges

        if (mfaSetupRequired && initiateAuthResponse.HttpStatusCode == HttpStatusCode.OK)
        {
            // Optionally enable MFA
            // "To work with optional MFA, you must build an interface in your app that prompts your users to select that
            // they want to set up MFA, then guides them through the API inputs to verify their additional sign-in factor."
            Console.WriteLine("Setup MFA for this account? 1) Yes 2) No");
            String mfaResponse = Console.ReadLine() ?? "";
            int mfaNumeric = 2;
            Int32.TryParse(mfaResponse, out mfaNumeric);
            bool mfa = mfaNumeric == 1;
            if (mfa)
            {
                await SetupMfa(initiateAuthResponse.AuthenticationResult.AccessToken);
                return await Authenticate();
            }
        }

        return true;
    }

    async Task<RespondToAuthChallengeResponse> SetNewPassword(String session, String username)
    {
        Console.Write("Please enter a new password: ");
        String password = Console.ReadLine() ?? "";

        Console.Write("Please enter the same password again: ");
        String passwordConfirm = Console.ReadLine() ?? "";

        if (password != passwordConfirm)
        {
            Console.WriteLine("Passwords do not match, please try again.");
            return await SetNewPassword(session, username);
        }

        var result = await cognitoService.RespondToAuthChallengeAsync(new RespondToAuthChallengeRequest()
        {
            ClientId = clientId,
            Session = session,
            ChallengeName = ChallengeNameType.NEW_PASSWORD_REQUIRED,
            ChallengeResponses = new Dictionary<string, string>()
            {
                { "USERNAME", username },
                { "NEW_PASSWORD", password }
            }
        });

        return result;
    }

    async Task<bool> SetupMfa(String accessToken)
    {
        var softwareTokenRequest = new AssociateSoftwareTokenRequest
        {
            AccessToken = accessToken,
        };

        var tokenResponse = await cognitoService.AssociateSoftwareTokenAsync(softwareTokenRequest);
        var secretCode = tokenResponse.SecretCode;

        Console.WriteLine($"Use the following secret code to set up your authenticator app: {secretCode}");
        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        String qrData = $"otpauth://totp/test?secret={secretCode}";
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q);
        AsciiQRCode qrCode = new AsciiQRCode(qrCodeData);
        Console.WriteLine(qrCode.GetGraphic(1));

        Console.Write("Once setup, enter the code provided by your authenticator app: ");
        String userCode = (Console.ReadLine() ?? "").Trim();

        var tokenRequest = new VerifySoftwareTokenRequest
        {
            AccessToken = accessToken,
            UserCode = userCode,
            FriendlyDeviceName = "Test",
        };

        var verifyResponse = await cognitoService.VerifySoftwareTokenAsync(tokenRequest);
        Console.WriteLine(verifyResponse);
        Console.WriteLine(verifyResponse.Status);

        return verifyResponse.Status == VerifySoftwareTokenResponseType.SUCCESS;
    }

    async Task<bool> AuthenticateWithMfa(String session, String username)
    {
        Console.Write("Please enter your MFA code: ");
        String token = Console.ReadLine() ?? "";

        var result = await cognitoService.RespondToAuthChallengeAsync(new RespondToAuthChallengeRequest()
        {
            ClientId = clientId,
            Session = session,
            ChallengeName = ChallengeNameType.SOFTWARE_TOKEN_MFA,
            ChallengeResponses = new Dictionary<string, string>()
            {
                { "USERNAME", username },
                { "SOFTWARE_TOKEN_MFA_CODE", token }
            }
        });

        return result.HttpStatusCode == HttpStatusCode.OK;
    }
}