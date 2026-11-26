using System;
using System.Threading;

namespace ConsoleTetris
{
    abstract class BaseGame
    {
        // 입력 기능
        // 갱신 기능
        // 렌더링 기능

        abstract public void Input();
        abstract public void Update();
        abstract public void Rendering();

        protected bool isRunning = true;

        public void Run()
        {
            while (isRunning)
            {
                Input();
                Update();
                Rendering();
                Thread.Sleep(33); // 약 30 FPS
            }
        }
    }

    class TetrisGame : myGameEngine
    {
        private const int BoardWidth = 10;
        private const int BoardHeight = 20;
        private const int OffsetX = 2;
        private const int OffsetY = 1;

        private int[,] board = new int[BoardHeight, BoardWidth];
        private Random rand = new Random();

        // 7가지 테트로미노 (I, O, T, S, Z, J, L)
        private readonly int[][,] shapes = new int[][,]
        {
            new int[,] { {0,0,0,0}, {1,1,1,1}, {0,0,0,0}, {0,0,0,0} }, // I
            new int[,] { {1,1}, {1,1} },                               // O
            new int[,] { {0,1,0}, {1,1,1}, {0,0,0} },                   // T
            new int[,] { {0,1,1}, {1,1,0}, {0,0,0} },                   // S
            new int[,] { {1,1,0}, {0,1,1}, {0,0,0} },                   // Z
            new int[,] { {1,0,0}, {1,1,1}, {0,0,0} },                   // J
            new int[,] { {0,0,1}, {1,1,1}, {0,0,0} }                    // L
        };

        private int[,] currentPiece;
        private int[,] nextPiece;
        private int curX, curY;

        private int score = 0;
        private int linesCleared = 0;
        private int level = 1;
        private bool isGameOver = false;

        private int dropCounter = 0;
        private int dropInterval = 15; // 프레임 단위 낙하 속도 (30FPS 기준 약 0.5초)

        public TetrisGame() : base(46, 24)
        {
            nextPiece = CloneShape(shapes[rand.Next(shapes.Length)]);
            SpawnPiece();
        }

        private int[,] CloneShape(int[,] shape)
        {
            int rows = shape.GetLength(0);
            int cols = shape.GetLength(1);
            int[,] copy = new int[rows, cols];
            Array.Copy(shape, copy, shape.Length);
            return copy;
        }

        private void SpawnPiece()
        {
            currentPiece = nextPiece;
            nextPiece = CloneShape(shapes[rand.Next(shapes.Length)]);

            curX = BoardWidth / 2 - currentPiece.GetLength(1) / 2;
            curY = 0;

            if (!IsValidPosition(currentPiece, curX, curY))
            {
                isGameOver = true;
            }
        }

        private bool IsValidPosition(int[,] piece, int targetX, int targetY)
        {
            int rows = piece.GetLength(0);
            int cols = piece.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (piece[r, c] == 0) continue;

                    int boardX = targetX + c;
                    int boardY = targetY + r;

                    if (boardX < 0 || boardX >= BoardWidth || boardY >= BoardHeight)
                        return false;

                    if (boardY >= 0 && board[boardY, boardX] != 0)
                        return false;
                }
            }
            return true;
        }

        private int[,] RotatePiece(int[,] piece)
        {
            int rows = piece.GetLength(0);
            int cols = piece.GetLength(1);
            int[,] rotated = new int[cols, rows];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    rotated[c, rows - 1 - r] = piece[r, c];
                }
            }
            return rotated;
        }

        private void LockPiece()
        {
            int rows = currentPiece.GetLength(0);
            int cols = currentPiece.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (currentPiece[r, c] != 0)
                    {
                        int boardY = curY + r;
                        int boardX = curX + c;
                        if (boardY >= 0 && boardY < BoardHeight && boardX >= 0 && boardX < BoardWidth)
                        {
                            board[boardY, boardX] = 1;
                        }
                    }
                }
            }

            ClearLines();
            SpawnPiece();
        }

        private void ClearLines()
        {
            int clearedNow = 0;

            for (int y = BoardHeight - 1; y >= 0; y--)
            {
                bool isFull = true;
                for (int x = 0; x < BoardWidth; x++)
                {
                    if (board[y, x] == 0)
                    {
                        isFull = false;
                        break;
                    }
                }

                if (isFull)
                {
                    clearedNow++;
                    for (int pullY = y; pullY > 0; pullY--)
                    {
                        for (int x = 0; x < BoardWidth; x++)
                        {
                            board[pullY, x] = board[pullY - 1, x];
                        }
                    }
                    for (int x = 0; x < BoardWidth; x++)
                    {
                        board[0, x] = 0;
                    }
                    y++; // 내려온 줄 다시 검사
                }
            }

            if (clearedNow > 0)
            {
                linesCleared += clearedNow;
                int[] lineScores = { 0, 100, 300, 500, 800 };
                score += lineScores[Math.Min(clearedNow, 4)] * level;
                level = (linesCleared / 10) + 1;
                dropInterval = Math.Max(3, 15 - (level - 1) * 2);
            }
        }

        private void ResetGame()
        {
            Array.Clear(board, 0, board.Length);
            score = 0;
            linesCleared = 0;
            level = 1;
            dropInterval = 15;
            dropCounter = 0;
            isGameOver = false;
            nextPiece = CloneShape(shapes[rand.Next(shapes.Length)]);
            SpawnPiece();
        }

        public override void Input()
        {
            ConsoleKey? key = ReadKeyNonBlocking();
            if (!key.HasValue) return;

            if (key == ConsoleKey.Escape)
            {
                isRunning = false;
                return;
            }

            if (isGameOver)
            {
                if (key == ConsoleKey.R)
                {
                    ResetGame();
                }
                return;
            }

            switch (key.Value)
            {
                case ConsoleKey.LeftArrow:
                case ConsoleKey.A:
                    if (IsValidPosition(currentPiece, curX - 1, curY))
                        curX--;
                    break;

                case ConsoleKey.RightArrow:
                case ConsoleKey.D:
                    if (IsValidPosition(currentPiece, curX + 1, curY))
                        curX++;
                    break;

                case ConsoleKey.DownArrow:
                case ConsoleKey.S:
                    if (IsValidPosition(currentPiece, curX, curY + 1))
                    {
                        curY++;
                        score += 1;
                        dropCounter = 0;
                    }
                    break;

                case ConsoleKey.UpArrow:
                case ConsoleKey.W:
                case ConsoleKey.X:
                    int[,] rotated = RotatePiece(currentPiece);
                    if (IsValidPosition(rotated, curX, curY))
                    {
                        currentPiece = rotated;
                    }
                    else if (IsValidPosition(rotated, curX - 1, curY))
                    {
                        curX--;
                        currentPiece = rotated;
                    }
                    else if (IsValidPosition(rotated, curX + 1, curY))
                    {
                        curX++;
                        currentPiece = rotated;
                    }
                    break;

                case ConsoleKey.Spacebar:
                    while (IsValidPosition(currentPiece, curX, curY + 1))
                    {
                        curY++;
                        score += 2;
                    }
                    LockPiece();
                    dropCounter = 0;
                    break;
            }
        }

        public override void Update()
        {
            if (isGameOver) return;

            dropCounter++;
            if (dropCounter >= dropInterval)
            {
                dropCounter = 0;
                if (IsValidPosition(currentPiece, curX, curY + 1))
                {
                    curY++;
                }
                else
                {
                    LockPiece();
                }
            }
        }

        public override void Rendering()
        {
            ClearBuffer();

            // 보드 외곽선 (블록 1칸을 가로 2문자로 표현해 정사각형 비율 유지)
            int boardPixelWidth = BoardWidth * 2;
            Draw(OffsetX - 1, OffsetY - 1, '+');
            Draw(OffsetX + boardPixelWidth, OffsetY - 1, '+');
            Draw(OffsetX - 1, OffsetY + BoardHeight, '+');
            Draw(OffsetX + boardPixelWidth, OffsetY + BoardHeight, '+');

            for (int x = 0; x < boardPixelWidth; x++)
            {
                Draw(OffsetX + x, OffsetY - 1, '-');
                Draw(OffsetX + x, OffsetY + BoardHeight, '-');
            }

            for (int y = 0; y < BoardHeight; y++)
            {
                Draw(OffsetX - 1, OffsetY + y, '|');
                Draw(OffsetX + boardPixelWidth, OffsetY + y, '|');
            }

            // 고정된 블록 그리기
            for (int y = 0; y < BoardHeight; y++)
            {
                for (int x = 0; x < BoardWidth; x++)
                {
                    int drawX = OffsetX + x * 2;
                    int drawY = OffsetY + y;

                    if (board[y, x] != 0)
                        DrawWideBlock(drawX, drawY, "[]");
                    else
                        DrawWideBlock(drawX, drawY, " .");
                }
            }

            // 현재 떨어지는 블록 그리기
            if (!isGameOver && currentPiece != null)
            {
                int rows = currentPiece.GetLength(0);
                int cols = currentPiece.GetLength(1);

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (currentPiece[r, c] != 0)
                        {
                            int drawX = OffsetX + (curX + c) * 2;
                            int drawY = OffsetY + (curY + r);
                            DrawWideBlock(drawX, drawY, "[]");
                        }
                    }
                }
            }

            // 우측 UI 패널 (점수, 다음 블록, 조작법)
            int uiX = OffsetX + boardPixelWidth + 4;
            DrawText(uiX, 1, "=== TETRIS ===");
            DrawText(uiX, 3, $"SCORE : {score}");
            DrawText(uiX, 4, $"LINES : {linesCleared}");
            DrawText(uiX, 5, $"LEVEL : {level}");

            DrawText(uiX, 7, "NEXT:");
            if (nextPiece != null)
            {
                int nRows = nextPiece.GetLength(0);
                int nCols = nextPiece.GetLength(1);
                for (int r = 0; r < nRows; r++)
                {
                    for (int c = 0; c < nCols; c++)
                    {
                        if (nextPiece[r, c] != 0)
                        {
                            DrawWideBlock(uiX + c * 2, 9 + r, "[]");
                        }
                    }
                }
            }

            DrawText(uiX, 14, "[CONTROLS]");
            DrawText(uiX, 15, "Left/Right : Move");
            DrawText(uiX, 16, "Up / W     : Rotate");
            DrawText(uiX, 17, "Down / S   : Soft Drop");
            DrawText(uiX, 18, "Space      : Hard Drop");
            DrawText(uiX, 19, "ESC        : Exit");

            if (isGameOver)
            {
                DrawText(OffsetX + 3, 9,  "================");
                DrawText(OffsetX + 3, 10, "   GAME OVER!   ");
                DrawText(OffsetX + 3, 11, "  Press R Retry ");
                DrawText(OffsetX + 3, 12, "================");
            }

            base.Rendering();
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            TetrisGame game = new TetrisGame();
            game.Run();
        }
    }
}
