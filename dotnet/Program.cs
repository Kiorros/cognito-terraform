using CognitoClient;

var result = await new AuthenticationHandler().Authenticate();

Console.WriteLine("Authentication result:");
Console.WriteLine(result);