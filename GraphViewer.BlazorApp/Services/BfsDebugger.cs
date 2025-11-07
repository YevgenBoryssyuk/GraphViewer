using Blazor.Diagrams;
using System.Diagnostics;
using Blazor.Diagrams.Core.Models;
using Blazor.Diagrams.Core.Models.Base;
using GraphViewer.BlazorApp.Components.Core;

namespace GraphViewer.BlazorApp.Services;

public sealed class BfsDebugger(GraphConsole GConsole)
{
    public bool Running { get; set; } = false;
    public int ActionCount { get; private set; } = 0;
    public HashSet<GraphNode.Model> OpenedNodes { get; } = [];

    public event Action? Rerender;

    public async Task RunAsync(BlazorDiagram diagram, bool reverse_order)
    {
        Stop(diagram);
        if(Running is true)
        {
            return;
        }
        if(FindSource(diagram) is not GraphNode.Model source)
        {
            GConsole.WriteLine("Початкова вершина не вибрана");
            return;
        }
        if(FindDestination(diagram) is not GraphNode.Model destination)
        {
            GConsole.WriteLine("Кінцева вершина не вибрана");
            return;
        }
        if(source == destination)
        {
            GConsole.WriteLine("Початкові та кінцеві вершини однакові");
            return;
        }
        if(source.Links.Count is 0)
        {
            GConsole.WriteLine("Початкова вершина не має з'єднань");
            return;
        }
        if(destination.Links.Count is 0)
        {
            GConsole.WriteLine("Кінцева вершина не має з'єднань");
            return;
        }
        Running = true;
        await Task.Run(RunSync);

        static GraphNode.Model? FindSource(BlazorDiagram diagram)
        {
            return (GraphNode.Model?)diagram.Nodes.FirstOrDefault(model => model is GraphNode.Model node && node.State is GraphNode.State.Source);
        }
        static GraphNode.Model? FindDestination(BlazorDiagram diagram)
        {
            return (GraphNode.Model?)diagram.Nodes.FirstOrDefault(model => model is GraphNode.Model node && node.State is GraphNode.State.Destination);
        }
        void RunSync()
        {
            TimeSpan time = TimeSpan.Zero;
            long timestamp = Stopwatch.GetTimestamp();
            Queue<GraphNode.Model> queue = [];
            List<GraphNode.Model[]> paths = [];
            queue.Enqueue(source);
            paths.Add([source]);
            while(queue.Count > 0)
            {
                GraphNode.Model node = queue.Dequeue();
                OpenedNodes.Add(node);
                GraphNode.Model[] path = paths.First(nodes => nodes.Contains(node) is true);
                paths.Remove(path);
                DrawPath(path);
                node.State |= GraphNode.State.Current;
                node.Refresh();
                foreach(BaseLinkModel model in (reverse_order is false ? node.Links : node.Links.Reverse()))
                {
                    ActionCount += 1;
                    var link = (LinkModel)model;
                    if(link.Source.Model == node)
                    {
                        if(link.SourceMarker is not null || queue.Contains(link.Target.Model) is true || OpenedNodes.Contains(link.Target.Model) is true)
                        {
                            continue;
                        }
                    }
                    if(link.Target.Model == node)
                    {
                        if(link.TargetMarker is not null || queue.Contains(link.Source.Model) is true || OpenedNodes.Contains(link.Source.Model) is true)
                        {
                            continue;
                        }
                    }
                    time += Stopwatch.GetElapsedTime(timestamp);
                    Task.Delay(200).GetAwaiter().GetResult();
                    timestamp = Stopwatch.GetTimestamp();
                    if(link.Source.Model == node)
                    {
                        var node2 = (GraphNode.Model)link.Target.Model!;
                        if(node2 == destination)
                        {
                            path = [..path, node2];
                            node.State &= ~GraphNode.State.Current;
                            node.Refresh();
                            link.Color = "violet";
                            link.Refresh();
                            node2.State |= GraphNode.State.PathPart;
                            node2.Refresh();
                            GConsole.WriteLine("Шлях знайдено!");
                            GConsole.WriteLine($"Кількість вершин: {path.Length}");
                            GConsole.WriteLine($"Кількість ребер/дуг: {path.Length - 1}");
                            GConsole.WriteLine($"Кількість оброблених ребер/дуг: {ActionCount}");
                            GConsole.WriteLine($"Кількість розкритих вершин: {OpenedNodes.Count}");
                            GConsole.WriteLine($"Час: {time + Stopwatch.GetElapsedTime(timestamp)}");
                            GConsole.WriteLine($"Шлях: {string.Join(" => ", path.Select(node => $"N[{node.Order}]"))}");
                            return;
                        }
                        queue.Enqueue(node2);
                        paths.Add([..path, node2]);
                    }
                    else if(link.Target.Model == node)
                    {
                        var node2 = (GraphNode.Model)link.Source.Model!;
                        if(node2 == destination)
                        {
                            path = [.. path, node2];
                            node.State &= ~GraphNode.State.Current;
                            node.Refresh();
                            link.Color = "violet";
                            link.Refresh();
                            node2.State |= GraphNode.State.PathPart;
                            node2.Refresh();
                            GConsole.WriteLine("Шлях знайдено!");
                            GConsole.WriteLine($"Кількість вершин: {path.Length}");
                            GConsole.WriteLine($"Кількість ребер/дуг: {path.Length - 1}");
                            GConsole.WriteLine($"Кількість оброблених ребер/дуг: {ActionCount}");
                            GConsole.WriteLine($"Кількість розкритих вершин: {OpenedNodes.Count}");
                            GConsole.WriteLine($"Час: {time + Stopwatch.GetElapsedTime(timestamp)}");
                            GConsole.WriteLine($"Шлях: {string.Join(" -> ", path.Select(node => $"N[{node.Order}]"))}");
                            return;
                        }
                        queue.Enqueue(node2);
                        paths.Add([..path, node2]);
                    }
                }
                node.State &= ~GraphNode.State.Current;
                node.Refresh();
            }
            GConsole.WriteLine("Шлях не знайдено!");
            return;

            void DrawPath(GraphNode.Model[] path)
            {
                diagram.Nodes.OfType<GraphNode.Model>().ToList().ForEach(node =>
                {
                    node.State &= ~GraphNode.State.Current;
                    node.State &= ~GraphNode.State.PathPart;
                    node.Refresh();
                });
                diagram.Links.OfType<LinkModel>().ToList().ForEach(link =>
                {
                    link.Color = null;
                    link.Refresh();
                });
                if(path.Length is 0)
                {
                    return;
                }
                GraphNode.Model node = path[0];
                node.State |= GraphNode.State.PathPart;
                node.Refresh();
                if(path.Length is 1)
                {
                    Rerender?.Invoke();
                    return;
                }
                foreach(GraphNode.Model node2 in path.Skip(1))
                {
                    node2.State |= GraphNode.State.PathPart;
                    node2.Refresh();
                    LinkModel link = FindLink(node, node2);
                    link.Color = "violet";
                    link.Refresh();
                    node = node2;
                }
                Rerender?.Invoke();

                LinkModel FindLink(GraphNode.Model left, GraphNode.Model right)
                {
                    foreach(BaseLinkModel link in diagram.Links)
                    {
                        if(link.Source.Model == left && link.Target.Model == right)
                        {
                            return (LinkModel)link;
                        }
                        if(link.Target.Model == left && link.Source.Model == right)
                        {
                            return (LinkModel)link;
                        }
                    }
                    throw new Exception("З'єднання не знайдено");
                }
            }
        }
    }
    public void Stop(BlazorDiagram diagram)
    {
        ActionCount = 0;
        OpenedNodes.Clear();
        diagram.Nodes.OfType<GraphNode.Model>().ToList().ForEach(node =>
        {
            node.State &= ~GraphNode.State.Current;
            node.State &= ~GraphNode.State.PathPart;
            node.Refresh();
        });
        diagram.Links.OfType<LinkModel>().ToList().ForEach(link =>
        {
            link.Color = null;
            link.Refresh();
        });
        GConsole.Clear();
        Running = false;
    }
}