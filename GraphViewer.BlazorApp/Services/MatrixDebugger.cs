using System.Diagnostics;

namespace GraphViewer.BlazorApp.Services;

public enum CellState
{
         Common = -0,
           Wall = -1,
         Source = -2,
    Destination = -3,
       PathPart = -4, 
}
public sealed class MatrixDebugger(GraphConsole GConsole)
{
    public List<List<CellState>> Matrix { get; private set; } = [[CellState.Common]];
    public int Rows
    {
        get => field;
        set
        {
            if(value <= 0)
            {
                return;
            }
            if(value > field)
            {
                for(int index = value - field; index > 0; index--)
                {
                    Matrix.Add(Enumerable.Repeat(CellState.Common, Columns).ToList());
                }
            }
            else if(value < field)
            {
                for(int index = field - value; index > 0; index--)
                {
                    Matrix.RemoveAt(Matrix.Count - 1);
                }
            }
            field = value;
        }
    } = 1;
    public int Columns
    {
        get => field;
        set
        {
            if(value <= 0)
            {
                return;
            }
            if(value > field)
            {
                foreach(List<CellState> list in Matrix)
                {
                    list.AddRange(Enumerable.Repeat(CellState.Common, value - field));
                }
            }
            else if(value < field)
            {
                foreach(List<CellState> list in Matrix)
                {
                    for(int index = field - value; index > 0; index--)
                    {
                        list.RemoveAt(list.Count - 1);
                    }
                }
            }
            field = value;
        }
    } = 1;
    public bool RookOperator { get; set; } = true;
    public bool BishopOperator { get; set; } = false;
    public bool Running { get; private set; } = false;

    public event Action? Rerender;

    public void ShiftCellState(int row, int column)
    {
        Matrix[row][column] -= 1;
        Matrix[row][column] = (CellState)((int)Matrix[row][column] % 4);
        if(Matrix[row][column] is CellState.Source)
        {
            foreach(List<CellState> list in Matrix)
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Source)
                    {
                        list[index2] = CellState.Common;
                    }
                }
            }
            Matrix[row][column] = CellState.Source;
        }
        if(Matrix[row][column] is CellState.Destination)
        {
            foreach(List<CellState> list in Matrix)
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Destination)
                    {
                        list[index2] = CellState.Common;
                    }
                }
            }
            Matrix[row][column] = CellState.Destination;
        }
    }
    public async Task OWS_Run()
    {
        Stop();
        if(Running is true)
        {
            return;
        }
        if(FindSource() is not (int source_row, int source_column))
        {
            GConsole.WriteLine("No source node found");
            return;
        }
        if(FindDestination() is not (int destination_row, int destination_column))
        {
            GConsole.WriteLine("No destination node found");
            return;
        }
        Running = true;
        await Task.Run(RunSync);

        (int Row, int Column)? FindSource()
        {
            foreach((int index, List<CellState> list) in Matrix.Index())
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Source)
                    {
                        return (index, index2);
                    }
                }
            }
            return null;
        }
        (int Row, int Column)? FindDestination()
        {
            foreach((int index, List<CellState> list) in Matrix.Index())
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Destination)
                    {
                        return (index, index2);
                    }
                }
            }
            return null;
        }
        void RunSync()
        {
            long timestamp = Stopwatch.GetTimestamp();
            TimeSpan time = TimeSpan.Zero;
            int current_index = 1;
            List<(int row, int column)> current_list = [(source_row, source_column)];
            List<(int row, int column)> new_list = [];
            do
            {
                foreach((int row, int column) in current_list)
                {
                    if(Matrix[row][column] is CellState.Destination)
                    {
                        time += Stopwatch.GetElapsedTime(timestamp);
                        GConsole.WriteLine($"CycleCount: {current_index}");
                        DrawPath(row, column);
                        return;
                    }
                    if(this.RookOperator is true)
                    {
                        RookOperator(row, column);
                    }
                    if(this.BishopOperator is true)
                    {
                        BishopOperator(row, column);
                    }
                }
                current_list = new_list;
                new_list = [];
                time += Stopwatch.GetElapsedTime(timestamp);
                Rerender?.Invoke();
                Task.Delay(500).GetAwaiter().GetResult();
                timestamp = Stopwatch.GetTimestamp();
                current_index += 1;
            }
            while(current_list.Count > 0);
            GConsole.WriteLine("Path not found");

            void RookOperator(int row, int column)
            {
                if(column < Columns - 1 && Matrix[row][column + 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row][column + 1] is not CellState.Destination)
                    {
                        Matrix[row][column + 1] = (CellState)current_index;
                    }
                    new_list.Add((row, column + 1));
                }
                if(column > 0 && Matrix[row][column - 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row][column - 1] is not CellState.Destination)
                    {
                        Matrix[row][column - 1] = (CellState)current_index;
                    }
                    new_list.Add((row, column - 1));
                }
                if(row < Rows - 1 && Matrix[row + 1][column] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row + 1][column] is not CellState.Destination)
                    {
                        Matrix[row + 1][column] = (CellState)current_index;
                    }
                    new_list.Add((row + 1, column));
                }
                if(row > 0 && Matrix[row - 1][column] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row - 1][column] is not CellState.Destination)
                    {
                        Matrix[row - 1][column] = (CellState)current_index;
                    }
                    new_list.Add((row - 1, column));
                }
            }
            void BishopOperator(int row, int column)
            {
                if(row < Rows - 1 && column < Columns - 1 && Matrix[row + 1][column + 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row + 1][column + 1] is not CellState.Destination)
                    {
                        Matrix[row + 1][column + 1] = (CellState)current_index;
                    }
                    new_list.Add((row + 1, column + 1));
                }
                if(row > 0 && column > 0 && Matrix[row - 1][column - 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row - 1][column - 1] is not CellState.Destination)
                    {
                        Matrix[row - 1][column - 1] = (CellState)current_index;
                    }
                    new_list.Add((row - 1, column - 1));
                }
                if(row < Rows - 1 && column > 0 && Matrix[row + 1][column - 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row + 1][column - 1] is not CellState.Destination)
                    {
                        Matrix[row + 1][column - 1] = (CellState)current_index;
                    }
                    new_list.Add((row + 1, column - 1));
                }
                if(row > 0 && column < Columns - 1 && Matrix[row - 1][column + 1] is CellState.Common or CellState.Destination)
                {
                    if(Matrix[row - 1][column + 1] is not CellState.Destination)
                    {
                        Matrix[row - 1][column + 1] = (CellState)current_index;
                    }
                    new_list.Add((row - 1, column + 1));
                }
            }
            void DrawPath(int row, int column)
            {
                Stack<(int, int)> stack = [];
                while(true)
                {
                    (int Row, int Column, CellState Cell)? rook = null;
                    (int Row, int Column, CellState Cell)? bishop = null;
                    if(this.RookOperator is true)
                    {
                        rook = MinRookOperator(row, column);
                    }
                    if(this.BishopOperator is true)
                    {
                        bishop = MinBishopOperator(row, column);
                    }
                    if(rook is null)
                    {
                        row = bishop!.Value.Row;
                        column = bishop.Value.Column;
                    }
                    else if(bishop is null)
                    {
                        row = rook.Value.Row;
                        column = rook.Value.Column;
                    }
                    else
                    {
                        if((CellState)int.Min((int)rook.Value.Cell, (int)bishop.Value.Cell) == rook.Value.Cell)
                        {
                            row = rook.Value.Row;
                            column = rook.Value.Column;
                        }
                        else
                        {
                            row = bishop.Value.Row;
                            column = bishop.Value.Column;
                        }
                    }
                    stack.Push((row, column));
                    if((int)Matrix[row][column] is 1)
                    {
                        Matrix[row][column] = CellState.PathPart;
                        time += Stopwatch.GetElapsedTime(timestamp);
                        Rerender?.Invoke();
                        Task.Delay(250).GetAwaiter().GetResult();
                        timestamp = Stopwatch.GetTimestamp();
                        break;
                    }
                    else
                    {
                        Matrix[row][column] = CellState.PathPart;
                        time += Stopwatch.GetElapsedTime(timestamp);
                        Rerender?.Invoke();
                        Task.Delay(250).GetAwaiter().GetResult();
                        timestamp = Stopwatch.GetTimestamp();
                    }
                }
                GConsole.WriteLine($"Time: {time}");
                GConsole.WriteLine($"Path: ({source_row}, {source_column}) => {string.Join(" => ", stack.Select(point => $"{point}"))} => ({destination_row}, {destination_column})");
                foreach(List<CellState> list in Matrix)
                {
                    for(int index = 0; index < list.Count; index++)
                    {
                        if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination and not CellState.PathPart)
                        {
                            list[index] = CellState.Common;
                        }
                    }
                }
                Rerender?.Invoke();

                (int Row, int Column, CellState Cell) MinRookOperator(int row, int column)
                {
                    (int Row, int Column, CellState Cell)? value1 = null;
                    (int Row, int Column, CellState Cell)? value2 = null;
                    (int Row, int Column, CellState Cell)? value3 = null;
                    (int Row, int Column, CellState Cell)? value4 = null;
                    if(column < Columns - 1 && Matrix[row][column + 1] > 0)
                    {
                        value1 = (row, column + 1, Matrix[row][column + 1]);
                    }
                    if(column > 0 && Matrix[row][column - 1] > 0)
                    {
                        value2 = (row, column - 1, Matrix[row][column - 1]);
                    }
                    if(row < Rows - 1 && Matrix[row + 1][column] > 0)
                    {
                        value3 = (row + 1, column, Matrix[row + 1][column]);
                    }
                    if(row > 0 && Matrix[row - 1][column] > 0)
                    {
                        value4 = (row - 1, column, Matrix[row - 1][column]);
                    }
                    IEnumerable<int> cells = [];
                    if(value1 is not null)
                    {
                        cells = cells.Append((int)value1.Value.Cell);
                    }
                    if(value2 is not null)
                    {
                        cells = cells.Append((int)value2.Value.Cell);
                    }
                    if(value3 is not null)
                    {
                        cells = cells.Append((int)value3.Value.Cell);
                    }
                    if(value4 is not null)
                    {
                        cells = cells.Append((int)value4.Value.Cell);
                    }
                    if(cells.Any() is false)
                    {
                        return (0, 0, (CellState)int.MaxValue);
                    }
                    CellState min = (CellState)cells.Min();
                    if(value1 is not null && value1.Value.Cell == min)
                    {
                        return value1.Value;
                    }
                    if(value2 is not null && value2.Value.Cell == min)
                    {
                        return value2.Value;
                    }
                    if(value3 is not null && value3.Value.Cell == min)
                    {
                        return value3.Value;
                    }
                    if(value4 is not null && value4.Value.Cell == min)
                    {
                        return value4.Value;
                    }
                    return (0, 0, CellState.Common);
                }
                (int Row, int Column, CellState Cell) MinBishopOperator(int row, int column)
                {
                    (int Row, int Column, CellState Cell)? value1 = null;
                    (int Row, int Column, CellState Cell)? value2 = null;
                    (int Row, int Column, CellState Cell)? value3 = null;
                    (int Row, int Column, CellState Cell)? value4 = null;
                    if(row < Rows - 1 && column < Columns - 1 && Matrix[row + 1][column + 1] > 0)
                    {
                        value1 = (row + 1, column + 1, Matrix[row + 1][column + 1]);
                    }
                    if(row > 0 && column > 0 && Matrix[row - 1][column - 1] > 0)
                    {
                        value2 = (row - 1, column - 1, Matrix[row - 1][column - 1]);
                    }
                    if(row < Rows - 1 && column > 0 && Matrix[row + 1][column - 1] > 0)
                    {
                        value3 = (row + 1, column - 1, Matrix[row + 1][column - 1]);
                    }
                    if(row > 0 && column < Columns - 1 && Matrix[row - 1][column + 1] > 0)
                    {
                        value4 = (row - 1, column + 1, Matrix[row - 1][column + 1]);
                    }
                    IEnumerable<int> cells = [];
                    if(value1 is not null)
                    {
                        cells = cells.Append((int)value1.Value.Cell);
                    }
                    if(value2 is not null)
                    {
                        cells = cells.Append((int)value2.Value.Cell);
                    }
                    if(value3 is not null)
                    {
                        cells = cells.Append((int)value3.Value.Cell);
                    }
                    if(value4 is not null)
                    {
                        cells = cells.Append((int)value4.Value.Cell);
                    }
                    if(cells.Any() is false)
                    {
                        return (0, 0, (CellState)int.MaxValue);
                    }
                    CellState min = (CellState)cells.Min();
                    if(value1 is not null && value1.Value.Cell == min)
                    {
                        return value1.Value;
                    }
                    if(value2 is not null && value2.Value.Cell == min)
                    {
                        return value2.Value;
                    }
                    if(value3 is not null && value3.Value.Cell == min)
                    {
                        return value3.Value;
                    }
                    if(value4 is not null && value4.Value.Cell == min)
                    {
                        return value4.Value;
                    }
                    return (0, 0, CellState.Common);
                }
            }
        }
    }
    public async Task TWS_Run()
    {
        Stop();
        if(Running is true)
        {
            return;
        }
        if(FindSource() is not (int source_row, int source_column))
        {
            GConsole.WriteLine("No source node found");
            return;
        }
        if(FindDestination() is not (int destination_row, int destination_column))
        {
            GConsole.WriteLine("No destination node found");
            return;
        }
        Running = true;
        await Task.Run(RunSync);

        (int Row, int Column)? FindSource()
        {
            foreach((int index, List<CellState> list) in Matrix.Index())
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Source)
                    {
                        return (index, index2);
                    }
                }
            }
            return null;
        }
        (int Row, int Column)? FindDestination()
        {
            foreach((int index, List<CellState> list) in Matrix.Index())
            {
                for(int index2 = 0; index2 < list.Count; index2++)
                {
                    if(list[index2] is CellState.Destination)
                    {
                        return (index, index2);
                    }
                }
            }
            return null;
        }
        void RunSync()
        {
            long timestamp = Stopwatch.GetTimestamp();
            TimeSpan time = TimeSpan.Zero;
            int current_index = 1;
            List<(int row, int column)> cells1 = [(source_row, source_column)];
            List<(int row, int column)> current_list1 = [(source_row, source_column)];
            List<(int row, int column)> new_list1 = [];
            List<(int row, int column)> cells2 = [(destination_row, destination_column)];
            List<(int row, int column)> current_list2 = [(destination_row, destination_column)];
            List<(int row, int column)> new_list2 = [];
            LinkedList<(int, int)> linked_list = [];
            do
            {
                foreach((int row, int column) in current_list1)
                {
                    if(this.RookOperator is true)
                    {
                        (int Row, int Column)? point = RookOperator1(row, column);
                        if(point is not null)
                        {
                            linked_list.AddFirst((row, column));
                            linked_list.AddLast(point.Value);
                            if(Matrix[row][column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[row][column] = CellState.PathPart;
                            }
                            if(Matrix[point.Value.Row][point.Value.Column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[point.Value.Row][point.Value.Column] = CellState.PathPart;
                            }
                            GConsole.WriteLine($"CycleCount: {current_index}");
                            DrawPath(row, column);
                            DrawPath(point.Value.Row, point.Value.Column);
                            GConsole.WriteLine($"Time: {time}");
                            GConsole.WriteLine($"Path: ({source_row}, {source_column}) => {string.Join(" => ", linked_list.Select(point => $"{point}"))} => ({destination_row}, {destination_column})");
                            foreach(List<CellState> list in Matrix)
                            {
                                for(int index = 0; index < list.Count; index++)
                                {
                                    if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination and not CellState.PathPart)
                                    {
                                        list[index] = CellState.Common;
                                    }
                                }
                            }
                            Rerender?.Invoke();
                            return;
                        }
                    }
                    if(this.BishopOperator is true)
                    {
                        (int Row, int Column)? point = BishopOperator1(row, column);
                        if(point is not null)
                        {
                            linked_list.AddFirst((row, column));
                            linked_list.AddLast(point.Value);
                            if(Matrix[row][column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[row][column] = CellState.PathPart;
                            }
                            if(Matrix[point.Value.Row][point.Value.Column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[point.Value.Row][point.Value.Column] = CellState.PathPart;
                            }
                            GConsole.WriteLine($"CycleCount: {current_index}");
                            DrawPath(row, column);
                            DrawPath(point.Value.Row, point.Value.Column);
                            GConsole.WriteLine($"Time: {time}");
                            GConsole.WriteLine($"Path: ({source_row}, {source_column}) => {string.Join(" => ", linked_list.Select(point => $"{point}"))} => ({destination_row}, {destination_column})");
                            foreach(List<CellState> list in Matrix)
                            {
                                for(int index = 0; index < list.Count; index++)
                                {
                                    if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination and not CellState.PathPart)
                                    {
                                        list[index] = CellState.Common;
                                    }
                                }
                            }
                            Rerender?.Invoke();
                            return;
                        }
                    }
                }
                current_list1 = new_list1;
                new_list1 = [];
                foreach((int row, int column) in current_list2)
                {
                    if(this.RookOperator is true)
                    {
                        (int Row, int Column)? point = RookOperator2(row, column);
                        if(point is not null)
                        {
                            linked_list.AddLast((row, column));
                            linked_list.AddFirst(point.Value);
                            if(Matrix[row][column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[row][column] = CellState.PathPart;
                            }
                            if(Matrix[point.Value.Row][point.Value.Column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[point.Value.Row][point.Value.Column] = CellState.PathPart;
                            }
                            GConsole.WriteLine($"CycleCount: {current_index}");
                            DrawPath(row, column);
                            DrawPath(point.Value.Row, point.Value.Column);
                            GConsole.WriteLine($"Time: {time}");
                            GConsole.WriteLine($"Path: ({source_row}, {source_column}) => {string.Join(" => ", linked_list.Select(point => $"{point}"))} => ({destination_row}, {destination_column})");
                            foreach(List<CellState> list in Matrix)
                            {
                                for(int index = 0; index < list.Count; index++)
                                {
                                    if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination and not CellState.PathPart)
                                    {
                                        list[index] = CellState.Common;
                                    }
                                }
                            }
                            Rerender?.Invoke();
                            return;
                        }
                    }
                    if(this.BishopOperator is true)
                    {
                        (int Row, int Column)? point = BishopOperator2(row, column);
                        if(point is not null)
                        {
                            linked_list.AddLast((row, column));
                            linked_list.AddFirst(point.Value);
                            if(Matrix[row][column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[row][column] = CellState.PathPart;
                            }
                            if(Matrix[point.Value.Row][point.Value.Column] is not CellState.Source and not CellState.Destination)
                            {
                                Matrix[point.Value.Row][point.Value.Column] = CellState.PathPart;
                            }
                            GConsole.WriteLine($"CycleCount: {current_index}");
                            DrawPath(row, column);
                            DrawPath(point.Value.Row, point.Value.Column);
                            GConsole.WriteLine($"Time: {time}");
                            GConsole.WriteLine($"Path: ({source_row}, {source_column}) => {string.Join(" => ", linked_list.Select(point => $"{point}"))} => ({destination_row}, {destination_column})");
                            foreach(List<CellState> list in Matrix)
                            {
                                for(int index = 0; index < list.Count; index++)
                                {
                                    if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination and not CellState.PathPart)
                                    {
                                        list[index] = CellState.Common;
                                    }
                                }
                            }
                            Rerender?.Invoke();
                            return;
                        }
                    }
                }
                current_list2 = new_list2;
                new_list2 = [];
                time += Stopwatch.GetElapsedTime(timestamp);
                Rerender?.Invoke();
                Task.Delay(500).GetAwaiter().GetResult();
                timestamp = Stopwatch.GetTimestamp();
                current_index += 1;
            }
            while(current_list1.Count > 0 || current_list2.Count > 0);
            GConsole.WriteLine("Path not found");

            (int Row, int Column)? RookOperator1(int row, int column)
            {
                if(column < Columns - 1)
                {
                    if(cells2.Contains((row, column + 1)) is true)
                    {
                        return (row, column + 1);
                    }
                    if(Matrix[row][column + 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row][column + 1] is not CellState.Destination)
                        {
                            Matrix[row][column + 1] = (CellState)current_index;
                        }
                        new_list1.Add((row, column + 1));
                        cells1.Add((row, column + 1));
                    }
                }
                if(column > 0)
                {
                    if(cells2.Contains((row, column - 1)) is true)
                    {
                        return (row, column - 1);
                    }
                    if(Matrix[row][column - 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row][column - 1] is not CellState.Destination)
                        {
                            Matrix[row][column - 1] = (CellState)current_index;
                        }
                        new_list1.Add((row, column - 1));
                        cells1.Add((row, column - 1));
                    }
                }
                if(row < Rows - 1)
                {
                    if(cells2.Contains((row + 1, column)) is true)
                    {
                        return (row + 1, column);
                    }
                    if(Matrix[row + 1][column] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row + 1][column] is not CellState.Destination)
                        {
                            Matrix[row + 1][column] = (CellState)current_index;
                        }
                        new_list1.Add((row + 1, column));
                        cells1.Add((row + 1, column));
                    }
                }
                if(row > 0)
                {
                    if(cells2.Contains((row - 1, column)) is true)
                    {
                        return (row - 1, column);
                    }
                    if(Matrix[row - 1][column] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row - 1][column] is not CellState.Destination)
                        {
                            Matrix[row - 1][column] = (CellState)current_index;
                        }
                        new_list1.Add((row - 1, column));
                        cells1.Add((row - 1, column));
                    }
                }
                return null;
            }
            (int Row, int Column)? BishopOperator1(int row, int column)
            {
                if(row < Rows - 1 && column < Columns - 1)
                {
                    if(cells2.Contains((row + 1, column + 1)) is true)
                    {
                        return (row + 1, column + 1);
                    }
                    if(Matrix[row + 1][column + 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row + 1][column + 1] is not CellState.Destination)
                        {
                            Matrix[row + 1][column + 1] = (CellState)current_index;
                        }
                        new_list1.Add((row + 1, column + 1));
                        cells1.Add((row + 1, column + 1));
                    }
                }
                if(row > 0 && column > 0)
                {
                    if(cells2.Contains((row - 1, column - 1)) is true)
                    {
                        return (row - 1, column - 1);
                    }
                    if(Matrix[row - 1][column - 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row - 1][column - 1] is not CellState.Destination)
                        {
                            Matrix[row - 1][column - 1] = (CellState)current_index;
                        }
                        new_list1.Add((row - 1, column - 1));
                        cells1.Add((row - 1, column - 1));
                    }
                }
                if(row < Rows - 1 && column > 0)
                {
                    if(cells2.Contains((row + 1, column - 1)) is true)
                    {
                        return (row + 1, column - 1);
                    }
                    if(Matrix[row + 1][column - 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row + 1][column - 1] is not CellState.Destination)
                        {
                            Matrix[row + 1][column - 1] = (CellState)current_index;
                        }
                        new_list1.Add((row + 1, column - 1));
                        cells1.Add((row + 1, column - 1));
                    }
                }
                if(row > 0 && column < Columns - 1)
                {
                    if(cells2.Contains((row - 1, column + 1)) is true)
                    {
                        return (row - 1, column + 1);
                    }
                    if(Matrix[row - 1][column + 1] is CellState.Common or CellState.Destination)
                    {
                        if(Matrix[row - 1][column + 1] is not CellState.Destination)
                        {
                            Matrix[row - 1][column + 1] = (CellState)current_index;
                        }
                        new_list1.Add((row - 1, column + 1));
                        cells1.Add((row - 1, column + 1));
                    }
                }
                return null;
            }
            (int Row, int Column)? RookOperator2(int row, int column)
            {
                if(column < Columns - 1)
                {
                    if(cells1.Contains((row, column + 1)) is true)
                    {
                        return (row, column + 1);
                    }
                    if(Matrix[row][column + 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row][column + 1] is not CellState.Source)
                        {
                            Matrix[row][column + 1] = (CellState)current_index;
                        }
                        new_list2.Add((row, column + 1));
                        cells2.Add((row, column + 1));
                    }
                }
                if(column > 0)
                {
                    if(cells1.Contains((row, column - 1)) is true)
                    {
                        return (row, column - 1);
                    }
                    if(Matrix[row][column - 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row][column - 1] is not CellState.Source)
                        {
                            Matrix[row][column - 1] = (CellState)current_index;
                        }
                        new_list2.Add((row, column - 1));
                        cells2.Add((row, column - 1));
                    }
                }
                if(row < Rows - 1)
                {
                    if(cells1.Contains((row + 1, column)) is true)
                    {
                        return (row + 1, column);
                    }
                    if(Matrix[row + 1][column] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row + 1][column] is not CellState.Source)
                        {
                            Matrix[row + 1][column] = (CellState)current_index;
                        }
                        new_list2.Add((row + 1, column));
                        cells2.Add((row + 1, column));
                    }
                }
                if(row > 0)
                {
                    if(cells1.Contains((row - 1, column)) is true)
                    {
                        return (row - 1, column);
                    }
                    if(Matrix[row - 1][column] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row - 1][column] is not CellState.Source)
                        {
                            Matrix[row - 1][column] = (CellState)current_index;
                        }
                        new_list2.Add((row - 1, column));
                        cells2.Add((row - 1, column));
                    }
                }
                return null;
            }
            (int Row, int Column)? BishopOperator2(int row, int column)
            {
                if(row < Rows - 1 && column < Columns - 1)
                {
                    if(cells1.Contains((row + 1, column + 1)) is true)
                    {
                        return (row + 1, column + 1);
                    }
                    if(Matrix[row + 1][column + 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row + 1][column + 1] is not CellState.Source)
                        {
                            Matrix[row + 1][column + 1] = (CellState)current_index;
                        }
                        new_list2.Add((row + 1, column + 1));
                        cells2.Add((row + 1, column + 1));
                    }
                }
                if(row > 0 && column > 0)
                {
                    if(cells1.Contains((row - 1, column - 1)) is true)
                    {
                        return (row - 1, column - 1);
                    }
                    if(Matrix[row - 1][column - 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row - 1][column - 1] is not CellState.Source)
                        {
                            Matrix[row - 1][column - 1] = (CellState)current_index;
                        }
                        new_list2.Add((row - 1, column - 1));
                        cells2.Add((row - 1, column - 1));
                    }
                }
                if(row < Rows - 1 && column > 0)
                {
                    if(cells1.Contains((row + 1, column - 1)) is true)
                    {
                        return (row + 1, column - 1);
                    }
                    if(Matrix[row + 1][column - 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row + 1][column - 1] is not CellState.Source)
                        {
                            Matrix[row + 1][column - 1] = (CellState)current_index;
                        }
                        new_list2.Add((row + 1, column - 1));
                        cells2.Add((row + 1, column - 1));
                    }
                }
                if(row > 0 && column < Columns - 1)
                {
                    if(cells1.Contains((row - 1, column + 1)) is true)
                    {
                        return (row - 1, column + 1);
                    }
                    if(Matrix[row - 1][column + 1] is CellState.Common or CellState.Source)
                    {
                        if(Matrix[row - 1][column + 1] is not CellState.Source)
                        {
                            Matrix[row - 1][column + 1] = (CellState)current_index;
                        }
                        new_list2.Add((row - 1, column + 1));
                        cells2.Add((row - 1, column + 1));
                    }
                }
                return null;
            }
            void DrawPath(int row, int column)
            {
                while(true)
                {
                    (int Row, int Column, CellState Cell)? rook = null;
                    (int Row, int Column, CellState Cell)? bishop = null;
                    if(this.RookOperator is true)
                    {
                        rook = MinRookOperator(row, column);
                    }
                    if(this.BishopOperator is true)
                    {
                        bishop = MinBishopOperator(row, column);
                    }
                    if(rook is null)
                    {
                        row = bishop!.Value.Row;
                        column = bishop.Value.Column;
                    }
                    else if(bishop is null)
                    {
                        row = rook.Value.Row;
                        column = rook.Value.Column;
                    }
                    else
                    {
                        if((CellState)int.Min((int)rook.Value.Cell, (int)bishop.Value.Cell) == rook.Value.Cell)
                        {
                            row = rook.Value.Row;
                            column = rook.Value.Column;
                        }
                        else
                        {
                            row = bishop.Value.Row;
                            column = bishop.Value.Column;
                        }
                    }
                    if(cells1.Contains((row, column)) is true)
                    {
                        linked_list.AddFirst((row, column));
                    }
                    else
                    {
                        linked_list.AddLast((row, column));
                    }
                    if((int)Matrix[row][column] is 1)
                    {
                        Matrix[row][column] = CellState.PathPart;
                        time += Stopwatch.GetElapsedTime(timestamp);
                        Rerender?.Invoke();
                        Task.Delay(250).GetAwaiter().GetResult();
                        timestamp = Stopwatch.GetTimestamp();
                        break;
                    }
                    else
                    {
                        Matrix[row][column] = CellState.PathPart;
                        time += Stopwatch.GetElapsedTime(timestamp);
                        Rerender?.Invoke();
                        Task.Delay(250).GetAwaiter().GetResult();
                        timestamp = Stopwatch.GetTimestamp();
                    }
                }
                
                (int Row, int Column, CellState Cell) MinRookOperator(int row, int column)
                {
                    (int Row, int Column, CellState Cell)? value1 = null;
                    (int Row, int Column, CellState Cell)? value2 = null;
                    (int Row, int Column, CellState Cell)? value3 = null;
                    (int Row, int Column, CellState Cell)? value4 = null;
                    if(column < Columns - 1 && Matrix[row][column + 1] > 0)
                    {
                        value1 = (row, column + 1, Matrix[row][column + 1]);
                    }
                    if(column > 0 && Matrix[row][column - 1] > 0)
                    {
                        value2 = (row, column - 1, Matrix[row][column - 1]);
                    }
                    if(row < Rows - 1 && Matrix[row + 1][column] > 0)
                    {
                        value3 = (row + 1, column, Matrix[row + 1][column]);
                    }
                    if(row > 0 && Matrix[row - 1][column] > 0)
                    {
                        value4 = (row - 1, column, Matrix[row - 1][column]);
                    }
                    IEnumerable<int> cells = [];
                    if(value1 is not null)
                    {
                        cells = cells.Append((int)value1.Value.Cell);
                    }
                    if(value2 is not null)
                    {
                        cells = cells.Append((int)value2.Value.Cell);
                    }
                    if(value3 is not null)
                    {
                        cells = cells.Append((int)value3.Value.Cell);
                    }
                    if(value4 is not null)
                    {
                        cells = cells.Append((int)value4.Value.Cell);
                    }
                    if(cells.Any() is false)
                    {
                        return (0, 0, (CellState)int.MaxValue);
                    }
                    CellState min = (CellState)cells.Min();
                    if(value1 is not null && value1.Value.Cell == min)
                    {
                        return value1.Value;
                    }
                    if(value2 is not null && value2.Value.Cell == min)
                    {
                        return value2.Value;
                    }
                    if(value3 is not null && value3.Value.Cell == min)
                    {
                        return value3.Value;
                    }
                    if(value4 is not null && value4.Value.Cell == min)
                    {
                        return value4.Value;
                    }
                    return (0, 0, CellState.Common);
                }
                (int Row, int Column, CellState Cell) MinBishopOperator(int row, int column)
                {
                    (int Row, int Column, CellState Cell)? value1 = null;
                    (int Row, int Column, CellState Cell)? value2 = null;
                    (int Row, int Column, CellState Cell)? value3 = null;
                    (int Row, int Column, CellState Cell)? value4 = null;
                    if(row < Rows - 1 && column < Columns - 1 && Matrix[row + 1][column + 1] > 0)
                    {
                        value1 = (row + 1, column + 1, Matrix[row + 1][column + 1]);
                    }
                    if(row > 0 && column > 0 && Matrix[row - 1][column - 1] > 0)
                    {
                        value2 = (row - 1, column - 1, Matrix[row - 1][column - 1]);
                    }
                    if(row < Rows - 1 && column > 0 && Matrix[row + 1][column - 1] > 0)
                    {
                        value3 = (row + 1, column - 1, Matrix[row + 1][column - 1]);
                    }
                    if(row > 0 && column < Columns - 1 && Matrix[row - 1][column + 1] > 0)
                    {
                        value4 = (row - 1, column + 1, Matrix[row - 1][column + 1]);
                    }
                    IEnumerable<int> cells = [];
                    if(value1 is not null)
                    {
                        cells = cells.Append((int)value1.Value.Cell);
                    }
                    if(value2 is not null)
                    {
                        cells = cells.Append((int)value2.Value.Cell);
                    }
                    if(value3 is not null)
                    {
                        cells = cells.Append((int)value3.Value.Cell);
                    }
                    if(value4 is not null)
                    {
                        cells = cells.Append((int)value4.Value.Cell);
                    }
                    if(cells.Any() is false)
                    {
                        return (0, 0, (CellState)int.MaxValue);
                    }
                    CellState min = (CellState)cells.Min();
                    if(value1 is not null && value1.Value.Cell == min)
                    {
                        return value1.Value;
                    }
                    if(value2 is not null && value2.Value.Cell == min)
                    {
                        return value2.Value;
                    }
                    if(value3 is not null && value3.Value.Cell == min)
                    {
                        return value3.Value;
                    }
                    if(value4 is not null && value4.Value.Cell == min)
                    {
                        return value4.Value;
                    }
                    return (0, 0, CellState.Common);
                }
            }
        }
    }
    public void Stop()
    {
        foreach(List<CellState> list in Matrix)
        {
            for(int index = 0; index < list.Count; index++)
            {
                if(list[index] is not CellState.Wall and not CellState.Source and not CellState.Destination)
                {
                    list[index] = CellState.Common;
                }
            }
        }
        GConsole.Clear();
        Running = false;
    }
}