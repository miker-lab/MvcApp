using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Extensions;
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
                        options.Authority = "https://localhost/realms/mvcapp";
                        options.ClientId = "dev-app";
                        options.ClientSecret = "";
                        //options.Scope.Add("openid");
                        options.Scope.Add("profile");
                        options.Scope.Add("roles");
                        options.SignedOutCallbackPath = "/sso/logout"; // Update signout callback path
                        options.GetClaimsFromUserInfoEndpoint = true;
                        //options.TokenValidationParameters = new TokenValidationParameters
                        //{
                        //    NameClaimType = "preferred_username",
                        //    RoleClaimType = "roles",
                        //};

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

                            //if (
                            //    context.Request.Path.Value != null
                            //    && !context.Request.Path.Value.Contains("sso/challange")
                            //)
                            //{
                            //    context.Response.StatusCode = 401;
                            //    context.HandleResponse();
                            //    return Task.CompletedTask;
                            //}

                            context.ProtocolMessage.TargetLinkUri =
                                context.Request.GetEncodedPathAndQuery();

                            return Task.FromResult(0);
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
