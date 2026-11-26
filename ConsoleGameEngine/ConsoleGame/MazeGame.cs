using System;
using System.Collections.Generic;
using System.Threading;
using ConsoleTetris;

// 최상위 문(Top-level statements) 진입점
MazeGame game = new MazeGame();
game.Run();

namespace ConsoleTetris
{
    abstract class BaseGame
    {
        public bool IsRunning { get; protected set; } = true;

        abstract public void Input();
        abstract public void Update();
        abstract public void Rendering();

        public void Run()
        {
            while (IsRunning)
            {
                Input();
                Update();
                Rendering();
                Thread.Sleep(33); // 약 30 FPS
            }

            Console.CursorVisible = true;
            Console.SetCursorPosition(0, 25);
        }
    }

    class myGameEngine : BaseGame
    {
        // 화면이 밀려나는 문제를 해결하기 위한 스크린 버퍼 크기
        protected readonly int width;
        protected readonly int height;

        private char[,] screenBuffer;
        private char[,] prevBuffer;

        public myGameEngine(int width = 56, int height = 24)
        {
            this.width = width;
            this.height = height;

            screenBuffer = new char[height, width];
            prevBuffer = new char[height, width];

            InitConsole();
            ClearBuffer();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    prevBuffer[y, x] = '\0';
                }
            }
        }

        private void InitConsole()
        {
            Console.CursorVisible = false;
            try
            {
                Console.SetWindowSize(width + 1, height + 1);
                Console.SetBufferSize(width + 1, height + 1);
            }
            catch
            {
                // 일부 터미널(Windows Terminal 등)에서는 창 크기 강제 조정이 제한될 수 있음
            }
            Console.Clear();
        }

        protected void ClearBuffer()
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    screenBuffer[y, x] = ' ';
                }
            }
        }

        protected void Draw(int x, int y, char c)
        {
            if (x >= 0 && x < width && y >= 0 && y < height)
            {
                screenBuffer[y, x] = c;
            }
        }

        protected void DrawText(int x, int y, string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                Draw(x + i, y, text[i]);
            }
        }

        // 콘솔 전각(2칸) 문자로 인해 다음 칸이 겹치는 문제 방지
        protected void DrawWideBlock(int x, int y, string twoCharBlock)
        {
            if (twoCharBlock.Length >= 2)
            {
                Draw(x, y, twoCharBlock[0]);
                Draw(x + 1, y, twoCharBlock[1]);
            }
        }

        protected ConsoleKey? ReadKeyNonBlocking()
        {
            if (Console.KeyAvailable)
            {
                return Console.ReadKey(true).Key;
            }
            return null;
        }

        public override void Input() { }
        public override void Update() { }

        public override void Rendering()
        {
            // 변경된 좌표만 덮어써서 화면 밀림 및 깜빡임 방지
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (screenBuffer[y, x] != prevBuffer[y, x])
                    {
                        Console.SetCursorPosition(x, y);
                        Console.Write(screenBuffer[y, x]);
                        prevBuffer[y, x] = screenBuffer[y, x];
                    }
                }
            }
        }
    }

    class MazeGame : myGameEngine
    {
        private const int MazeWidth = 17;  // 홀수 크기
        private const int MazeHeight = 17; // 홀수 크기
        private const int OffsetX = 2;
        private const int OffsetY = 2;

        private int[,] maze; // 0: 길, 1: 벽
        private int playerX;
        private int playerY;
        private int goalX;
        private int goalY;

        private int stage = 1;
        private int moves = 0;
        private bool isStageClear = false;
        private Random rand = new Random();

        public MazeGame() : base(60, 22)
        {
            GenerateNewMaze();
        }

        private void GenerateNewMaze()
        {
            maze = new int[MazeHeight, MazeWidth];

            // 전체를 벽(1)으로 초기화
            for (int y = 0; y < MazeHeight; y++)
            {
                for (int x = 0; x < MazeWidth; x++)
                {
                    maze[y, x] = 1;
                }
            }

            // 재귀적 백트래킹(DFS)으로 랜덤 미로 생성
            CarveMaze(1, 1);

            playerX = 1;
            playerY = 1;
            goalX = MazeWidth - 2;
            goalY = MazeHeight - 2;
            maze[goalY, goalX] = 0;

            moves = 0;
            isStageClear = false;
        }

        private void CarveMaze(int cx, int cy)
        {
            maze[cy, cx] = 0;

            int[] dx = { 0, 0, -2, 2 };
            int[] dy = { -2, 2, 0, 0 };
            int[] order = { 0, 1, 2, 3 };

            // 방향 무작위 섞기
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = rand.Next(i + 1);
                int temp = order[i];
                order[i] = order[j];
                order[j] = temp;
            }

            foreach (int dir in order)
            {
                int nx = cx + dx[dir];
                int ny = cy + dy[dir];

                if (nx > 0 && nx < MazeWidth - 1 && ny > 0 && ny < MazeHeight - 1)
                {
                    if (maze[ny, nx] == 1)
                    {
                        maze[cy + dy[dir] / 2, cx + dx[dir] / 2] = 0;
                        CarveMaze(nx, ny);
                    }
                }
            }
        }

        public override void Input()
        {
            ConsoleKey? key = ReadKeyNonBlocking();
            if (key == null) return;

            if (key == ConsoleKey.Escape)
            {
                IsRunning = false;
                return;
            }

            if (key == ConsoleKey.R)
            {
                GenerateNewMaze();
                return;
            }

            if (isStageClear)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                {
                    stage++;
                    GenerateNewMaze();
                }
                return;
            }

            int nextX = playerX;
            int nextY = playerY;

            switch (key)
            {
                case ConsoleKey.UpArrow:
                case ConsoleKey.W:
                    nextY--;
                    break;
                case ConsoleKey.DownArrow:
                case ConsoleKey.S:
                    nextY++;
                    break;
                case ConsoleKey.LeftArrow:
                case ConsoleKey.A:
                    nextX--;
                    break;
                case ConsoleKey.RightArrow:
                case ConsoleKey.D:
                    nextX++;
                    break;
            }

            if (nextX >= 0 && nextX < MazeWidth && nextY >= 0 && nextY < MazeHeight)
            {
                if (maze[nextY, nextX] == 0)
                {
                    playerX = nextX;
                    playerY = nextY;
                    moves++;
                }
            }
        }

        public override void Update()
        {
            if (!isStageClear && playerX == goalX && playerY == goalY)
            {
                isStageClear = true;
            }
        }

        public override void Rendering()
        {
            ClearBuffer();

            // 미로 렌더링 (가로 2칸 단위)
            for (int y = 0; y < MazeHeight; y++)
            {
                for (int x = 0; x < MazeWidth; x++)
                {
                    int drawX = OffsetX + x * 2;
                    int drawY = OffsetY + y;

                    if (x == playerX && y == playerY)
                    {
                        DrawWideBlock(drawX, drawY, "@@");
                    }
                    else if (x == goalX && y == goalY)
                    {
                        DrawWideBlock(drawX, drawY, "EX");
                    }
                    else if (maze[y, x] == 1)
                    {
                        DrawWideBlock(drawX, drawY, "##");
                    }
                    else
                    {
                        DrawWideBlock(drawX, drawY, "  ");
                    }
                }
            }

            // 우측 상태 및 조작법 UI
            int uiX = OffsetX + MazeWidth * 2 + 3;
            DrawText(uiX, 2, "=== MAZE GAME ===");
            DrawText(uiX, 4, $"STAGE : {stage}");
            DrawText(uiX, 5, $"MOVES : {moves}");

            DrawText(uiX, 8, "[ CONTROLS ]");
            DrawText(uiX, 9, "Move : Arrows / WASD");
            DrawText(uiX, 10, "New  : R");
            DrawText(uiX, 11, "Quit : ESC");

            DrawText(uiX, 14, "[ LEGEND ]");
            DrawText(uiX, 15, "@@ : Player");
            DrawText(uiX, 16, "EX : Exit");
            DrawText(uiX, 17, "## : Wall");

            if (isStageClear)
            {
                DrawText(uiX, 19, "** STAGE CLEAR! **");
                DrawText(uiX, 20, "Press ENTER for Next");
            }

            base.Rendering();
        }
    }
}
