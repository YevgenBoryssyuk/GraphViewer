using Blazorise;
using Blazor.Diagrams;
using Blazorise.Tailwind;
using Blazor.Diagrams.Options;
using Blazorise.Icons.FontAwesome;
using GraphViewer.BlazorApp.Models;
using Microsoft.Extensions.Logging;
using GraphViewer.BlazorApp.Services;
using Blazor.Diagrams.Core.Behaviors;
using GraphViewer.BlazorApp.Components.Core;

namespace GraphViewer.BlazorApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>().ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });
            builder.Services.AddBlazorise().AddFontAwesomeIcons().AddTailwindProviders().AddTailwindComponents();
            builder.Services.AddMauiBlazorWebView();
            builder.Services.AddScoped<GraphConsole>();
            builder.Services.AddScoped<DfsDebugger>();
            builder.Services.AddScoped<BfsDebugger>();
            builder.Services.AddScoped(service =>
            {
                BlazorDiagramOptions options = new()
                {
                    AllowMultiSelection = true
                };
                BlazorDiagram diagram = new(options);
                diagram.RegisterComponent<GraphNode.Model, GraphNode>();
                diagram.UnregisterBehavior<DragMovablesBehavior>();
                diagram.RegisterBehavior(new GraphDragBehavior(diagram));
                diagram.RegisterBehavior(new AddNodeBehavior(diagram));
                return diagram;
            });
            builder.Services.AddScoped<MatrixDebugger>();
#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif
            return builder.Build();
        }
    }
}