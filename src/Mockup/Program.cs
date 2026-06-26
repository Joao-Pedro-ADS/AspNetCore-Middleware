using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Mockup;
using Mockup.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// A API roda nesta porta (perfil "http" do projeto Api).
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5042") });
builder.Services.AddSingleton<AuthState>();

await builder.Build().RunAsync();
