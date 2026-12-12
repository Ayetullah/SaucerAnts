using System;
using System.Collections.Generic;
using static SaucerAnts.AntPassagePuzzle;

namespace SaucerAnts
{
    internal interface IObstacleBoard
    {
        char ColorAt(int cell);
        bool HasAnts(char color);
        int NeighborsRemaining(int cell, int remaining);
        int KeyRemaining(int cell);
    }

    internal sealed class AntPassageYard : IObstacleBoard
    {
        private readonly AntPassageLevels.Definition definition;
        private readonly char[] cells;
        private readonly bool[] holes;
        private readonly BoardObstacle[] obstacles;
        private readonly int[] reachQueue, reachProbe;
        private readonly bool?[] reachableByExit;

        internal AntPassageYard(AntPassageLevels.Definition definition)
        {
            this.definition = definition;
            cells = definition.Yard.ToCharArray();
            holes = new bool[cells.Length];
            obstacles = new BoardObstacle[cells.Length];
            reachQueue = new int[cells.Length];
            reachProbe = new int[cells.Length];
            reachableByExit = new bool?[definition.ExitCells.Length];
            foreach (int hole in definition.ExitCells) holes[hole] = true;
            foreach (BoardObstacle obstacle in definition.Obstacles) obstacles[obstacle.Cell] = obstacle;
        }

        public char ColorAt(int cell) => cells[cell];
        public bool HasAnts(char color) => Array.IndexOf(cells, color) >= 0;
        internal BoardObstacle ObstacleAt(int cell) => obstacles[cell];
        internal int ObstacleRemaining(BoardObstacle obstacle) => obstacle.Remaining(this);

        internal bool IsExitLocked(int exit)
        {
            foreach (BoardObstacle obstacle in definition.Obstacles)
                if (obstacle.LockedExit == exit && obstacle.Remaining(this) > 0)
                    return true;
            return false;
        }

        internal void Clear(IReadOnlyList<int> group)
        {
            foreach (int cell in group) cells[cell] = Empty;
            Array.Clear(reachableByExit, 0, reachableByExit.Length);
        }

        internal bool HasReachableAnt(int exit)
        {
            if ((uint)exit >= reachableByExit.Length) return false;
            if (reachableByExit[exit] is bool cached) return cached;
            bool reachable = HasAnts(AntColors[exit]) && Scan(exit, reachProbe, null, 1);
            reachableByExit[exit] = reachable;
            return reachable;
        }

        internal Group Reach(int exit, int capacity = int.MaxValue)
        {
            var parents = new int[cells.Length];
            var ants = new List<int>();
            if ((uint)exit < definition.ExitCells.Length) Scan(exit, parents, ants, capacity);
            return new Group(ants, parents);
        }

        private bool Scan(int exit, int[] parents, List<int> ants, int capacity)
        {
            if (IsExitLocked(exit)) return false;
            char color = AntColors[exit];
            int hole = definition.ExitCells[exit];
            Array.Fill(parents, -2);
            parents[hole] = -1;
            int head = 0, tail = 1;
            reachQueue[0] = hole;
            while (head < tail)
            {
                int from = reachQueue[head++];
                int x = from % Columns;
                if (from >= Columns && Visit(from - Columns, from)) return true;
                if (x > 0 && Visit(from - 1, from)) return true;
                if (x < Columns - 1 && Visit(from + 1, from)) return true;
                if (from < cells.Length - Columns && Visit(from + Columns, from)) return true;
            }
            return ants != null && ants.Count != 0;

            bool Visit(int cell, int parent)
            {
                if (parents[cell] != -2 || holes[cell]) return false;
                char occupant = cells[cell];
                if (occupant != Empty && occupant != color) return false;
                if (occupant == color)
                {
                    BoardObstacle obstacle = obstacles[cell];
                    if (obstacle.BlocksAnt && obstacle.Remaining(this) > 0) return false;
                    if (ants == null) return true;
                    ants.Add(cell);
                }
                parents[cell] = parent;
                reachQueue[tail++] = cell;
                return ants != null && ants.Count == capacity;
            }
        }

        public int NeighborsRemaining(int cell, int remaining)
        {
            if (cells[cell] == Empty) return 0;
            if (cell >= Columns && WasCleared(cell - Columns)) remaining--;
            if (cell % Columns > 0 && WasCleared(cell - 1)) remaining--;
            if (cell % Columns < Columns - 1 && WasCleared(cell + 1)) remaining--;
            if (cell < cells.Length - Columns && WasCleared(cell + Columns)) remaining--;
            return Math.Max(0, remaining);
        }

        public int KeyRemaining(int cell)
        {
            int source = definition.ExitCells.IndexOf(cell);
            if (source < 0) return 0;
            char color = AntColors[source];
            for (int index = 0; index < cells.Length; index++)
                if (definition.Yard[index] == color && cells[index] == Empty) return 0;
            return 1;
        }

        private bool WasCleared(int cell) => definition.Yard[cell] != Empty && cells[cell] == Empty;
    }
}
