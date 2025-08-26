using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using MvcApp.Authentication;

namespace MvcApp
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();
            builder.Services.AddSession();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddTransient<IClaimsTransformation, MyClaimsTransformation>();

            // Configure EF Core with SQL Server
            //builder.Services.AddDbContext<MvcAppDbContext>(options =>
            //    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
            //);
            JsonWebTokenHandler.DefaultInboundClaimTypeMap.Clear();

            builder
                .Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        KeycloakAuthenticationDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = KeycloakAuthenticationDefaults.ChallengeScheme;
                    options.DefaultSignInScheme = KeycloakAuthenticationDefaults.SignInScheme;
                })
                .AddCookie(
                    KeycloakAuthenticationDefaults.AuthenticationScheme,
                    options =>
                    {
                        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                        options.Cookie.HttpOnly = true;
                        options.Events.OnRedirectToLogin = context =>
                        {
                            if (context.Request.Path != "/sso/callback")
                            {
                                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                            }

                            return Task.CompletedTask;
                        };
                        options.Events.OnRedirectToAccessDenied = context =>
                        {
                            context.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                            return Task.CompletedTask;
                        };
                    }
                )
                .AddOpenIdConnect(
                    authenticationScheme: KeycloakAuthenticationDefaults.ChallengeScheme,
                    options =>
                    {
                        options.SignInScheme = KeycloakAuthenticationDefaults.SignInScheme;
                        options.ResponseType = OpenIdConnectResponseType.Code;
                        options.SaveTokens = false;
                        options.CallbackPath = "/sso/callback"; // Update callback path
                        options.GetClaimsFromUserInfoEndpoint = true;
                        options.Authority = "http://localhost:8080/realms/mvcapp";
                        options.ClientId = "dev-app-token";
                        //options.ClientSecret = "";
                        //options.Scope.Add("openid");
                        options.Scope.Add("profile");
                        options.Scope.Add("roles");
                        options.SignedOutCallbackPath = "/sso/logout"; // Update signout callback path
                        options.GetClaimsFromUserInfoEndpoint = true;
                        //options.SetParameter("response_mode", "query"); // or "form_post", depending on your flow
                        options.UsePkce = false; // optional, but recommended
                        options.RequireHttpsMetadata = false; // Set to false for local development with HTTP
                        //options.EnablePushedAuthorizationRequests = false;
                        //options.TokenValidationParameters = new TokenValidationParameters
                        //{
                        //    NameClaimType = "preferred_username",
                        //    RoleClaimType = "roles",
                        //};

                        options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;

                        options.ResponseMode = OpenIdConnectResponseMode.FormPost;

                        options.ProtocolValidator = new OpenIdConnectProtocolValidator
                        {
                            RequireNonce = false,
                            RequireState = true,
                        };

                        options.Events.OnAuthenticationFailed = context =>
                        {
                            Console.WriteLine($"Authentication failed: {context.Exception}");
                            return Task.CompletedTask;
                        };

                        options.Events.OnRedirectToIdentityProvider = context =>
                        {
                            Console.WriteLine(
                                $"Redirect URI: {context.ProtocolMessage.RedirectUri}"
                            );

                            var now = DateTime.UtcNow;
                            var privateKeyPem = File.ReadAllText($"C:\\Temp\\private_key.pem");
                            var rsa = RSA.Create();
                            rsa.ImportFromPem(privateKeyPem.ToCharArray());
                            var securityKey = new RsaSecurityKey(rsa);
                            var credentials = new SigningCredentials(
                                securityKey,
                                SecurityAlgorithms.RsaSha256
                            );

                            var handler = new JwtSecurityTokenHandler();

                            var nonce = Guid.NewGuid().ToString("N");

                            var properties = context.Properties;

                            //context.Properties.Items["OpenIdConnect.Code.RedirectUri"] =
                            //    "https://localhost:7130/sso/callback";

                            //context.Properties.Items[".nonce"] = nonce;
                            //context.ProtocolMessage.Nonce = nonce;

                            //var protectedState = context.Options.StateDataFormat.Protect(
                            //     properties
                            //);

                            //context.ProtocolMessage.State = protectedState;

                            //context.Properties.Items[".xsrf"] = protectedState;

                            // Required claims inside the request object
                            var jwt = new JwtSecurityToken(
                                issuer: context.Options.ClientId,
                                audience: context.Options.ClientId,
                                notBefore: now,
                                expires: now.AddMinutes(5),
                                claims: new[]
                                {
                                    new Claim("response_type", "code"),
                                    new Claim("client_id", context.Options.ClientId),
                                    new Claim(
                                        "redirect_uri",
                                        "https://localhost:7130/sso/callback"
                                    ),
                                    new Claim("scope", string.Join(" ", context.Options.Scope)),
                                    //new Claim("state", protectedState),
                                    //new Claim("nonce", nonce),
                                    new Claim("jti", Guid.NewGuid().ToString()),
                                    new Claim(
                                        "iat",
                                        EpochTime.GetIntDate(now).ToString(),
                                        ClaimValueTypes.Integer64
                                    ),
                                    new Claim("response_mode", "form_post"),
                                },
                                signingCredentials: credentials
                            );

                            var requestObject = handler.WriteToken(jwt);

                            //if (
                            //    context.Request.Path.Value != null
                            //    && !context.Request.Path.Value.Contains("sso/challange")
                            //)
                            //{
                            //    context.Response.StatusCode = 401;
                            //    context.HandleResponse();
                            //    return Task.CompletedTask;
                            //}

                            // Remove standard parameters and pass request object instead
                            //context.ProtocolMessage.Parameters.Clear();
                            //context.ProtocolMessage.SetParameter("request", requestObject);

                            //context.ProtocolMessage.TargetLinkUri =
                            //    context.Request.GetEncodedPathAndQuery();

                            context.ProtocolMessage.SetParameter("request", requestObject);

                            // Build your custom redirect URI manually
                            //var authorizationEndpoint =
                            //    $"{context.Options.Authority}/protocol/openid-connect/auth";
                            //var redirectUri = QueryHelpers.AddQueryString(
                            //    authorizationEndpoint,
                            //    "request",
                            //    requestObject
                            //);

                            //redirectUri = QueryHelpers.AddQueryString(
                            //    redirectUri,
                            //    "client_id",
                            //    context.Options.ClientId
                            //);
                            //redirectUri = QueryHelpers.AddQueryString(
                            //    redirectUri,
                            //    "state",
                            //    protectedState
                            //);

                            //context.Response.Redirect(redirectUri);
                            //context.HandleResponse(); // <-- Key part to stop middleware

                            //foreach (var kv in properties.Items)
                            //{
                            //    Console.WriteLine($"Property: {kv.Key} = {kv.Value}");
                            //}

                            return Task.CompletedTask;
                        };

                        options.Events.OnUserInformationReceived = context =>
                        {
                            Console.WriteLine(
                                $"User information received: {context.User.ToString()}"
                            );

                            var token = context.ProtocolMessage.AccessToken;
                            var user = context.User;

                            // Store the access token in the session
                            context.Properties!.StoreTokens(
                                new List<AuthenticationToken>
                                {
                                    new AuthenticationToken
                                    {
                                        Name = "access_token",
                                        Value = token,
                                    },
                                    new AuthenticationToken
                                    {
                                        Name = "refresh_token",
                                        Value = context.ProtocolMessage.RefreshToken,
                                    },
                                    new AuthenticationToken
                                    {
                                        Name = "id_token",
                                        Value = context.ProtocolMessage.IdToken,
                                    },
                                }
                            );

                            return Task.CompletedTask;
                        };

                        options.Events.OnRemoteFailure = context =>
                        {
                            Console.WriteLine($"Remote failure: {context.Failure}");
                            //context.HandleResponse();
                            //  context.Response.Redirect("/Home/Error");
                            return Task.CompletedTask;
                        };

                        options.Events.OnAuthorizationCodeReceived = context =>
                        {
                            Console.WriteLine(
                                $"Authorization code received: {context.ProtocolMessage.Code}"
                            );

                            var privateKeyPem = File.ReadAllText($"C:\\Temp\\private_key.pem");
                            var rsa = RSA.Create();
                            rsa.ImportFromPem(privateKeyPem.ToCharArray());
                            var securityKey = new RsaSecurityKey(rsa);
                            var credentials = new SigningCredentials(
                                securityKey,
                                SecurityAlgorithms.RsaSha256
                            );

                            var handler = new JwtSecurityTokenHandler();
                            var now = DateTime.UtcNow;
                            var jti = Guid.NewGuid().ToString("N"); // Unique JWT ID
                            var jwt = new JwtSecurityToken(
                                issuer: options.ClientId,
                                //audience: options.ClientId,
                                audience: $"{options.Authority}/protocol/openid-connect/token",
                                claims: new[]
                                {
                                    new Claim("sub", options.ClientId),
                                    new Claim("jti", jti),
                                    new Claim(
                                        "iat",
                                        EpochTime.GetIntDate(now).ToString(),
                                        ClaimValueTypes.Integer64
                                    ),
                                },
                                notBefore: now,
                                expires: now.AddMinutes(5),
                                signingCredentials: credentials
                            );

                            var clientAssertion = handler.WriteToken(jwt);

                            Console.WriteLine($"Client assertion: {clientAssertion}");

                            context.TokenEndpointRequest.ClientAssertionType =
                                "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";
                            context.TokenEndpointRequest.ClientAssertion = clientAssertion;

                            // You can handle the authorization code here if needed
                            // For example, you can exchange it for tokens manually
                            return Task.CompletedTask;
                        };

                        options.Events.OnTokenResponseReceived = context =>
                        {
                            Console.WriteLine(
                                $"Token response received: {context.TokenEndpointResponse}"
                            );
                            // You can handle the token response here if needed
                            // For example, you can store tokens in the session or database
                            var accessToken = context.TokenEndpointResponse.AccessToken;
                            var refreshToken = context.TokenEndpointResponse.RefreshToken;
                            var idToken = context.TokenEndpointResponse.IdToken;
                            //context.Properties!.StoreTokens(
                            //    new List<AuthenticationToken>
                            //    {
                            //        new AuthenticationToken
                            //        {
                            //            Name = "access_token",
                            //            Value = accessToken,
                            //        },
                            //        new AuthenticationToken
                            //        {
                            //            Name = "refresh_token",
                            //            Value = refreshToken,
                            //        },
                            //        new AuthenticationToken
                            //        {
                            //            Name = "id_token",
                            //            Value = idToken,
                            //        },
                            //    }
                            //);
                            return Task.CompletedTask;
                        };
                    }
                );

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}"
            );

            app.Run();
        }
    }
}
