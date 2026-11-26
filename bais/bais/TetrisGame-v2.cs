using System;
using System.Collections.Generic;
using System.Threading;

public class TetrisGame
{
    // 회전 가능한 블록을 구분하는 인터페이스
    public interface IRollable
    {
        void Rotate(int[,] board, int width, int height);
    }

    // 모든 블록의 공통 기능을 담은 추상 클래스
    public abstract class Block
    {
        public string Shape { get; protected set; }
        public ConsoleColor Color { get; protected set; }
        public int[,] Matrix { get; protected set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Id { get; protected set; }

        protected Block(string shape, ConsoleColor color, int[,] matrix, int id)
        {
            Shape = shape;
            Color = color;
            Matrix = matrix;
            Id = id;
            X = 3;
            Y = 0;
        }

        public bool CanMove(int dx, int dy, int[,] board, int width, int height)
        {
            int rows = Matrix.GetLength(0);
            int cols = Matrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (Matrix[r, c] != 0)
                    {
                        int nx = X + c + dx;
                        int ny = Y + r + dy;

                        if (nx < 0 || nx >= width || ny >= height)
                            return false;

                        if (ny >= 0 && board[ny, nx] != 0)
                            return false;
                    }
                }
            }
            return true;
        }

        public void Move(int dx, int dy)
        {
            X += dx;
            Y += dy;
        }

        public virtual void OnPlaced(int[,] board, ConsoleColor[,] colorBoard, bool[,] weakBoard, int width, int height)
        {
            int rows = Matrix.GetLength(0);
            int cols = Matrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (Matrix[r, c] != 0)
                    {
                        int bx = X + c;
                        int by = Y + r;
                        if (by >= 0 && by < height && bx >= 0 && bx < width)
                        {
                            board[by, bx] = Id;
                            colorBoard[by, bx] = Color;
                        }
                    }
                }
            }
        }
    }

    // 회전 가능한 일반 블록 기반 클래스
    public abstract class RollableBlock : Block, IRollable
    {
        protected RollableBlock(string shape, ConsoleColor color, int[,] matrix, int id)
            : base(shape, color, matrix, id) { }

        public void Rotate(int[,] board, int width, int height)
        {
            int rows = Matrix.GetLength(0);
            int cols = Matrix.GetLength(1);
            int[,] rotated = new int[cols, rows];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    rotated[c, rows - 1 - r] = Matrix[r, c];
                }
            }

            if (IsValidMatrix(rotated, X, Y, board, width, height))
            {
                Matrix = rotated;
            }
            else if (IsValidMatrix(rotated, X - 1, Y, board, width, height))
            {
                X -= 1;
                Matrix = rotated;
            }
            else if (IsValidMatrix(rotated, X + 1, Y, board, width, height))
            {
                X += 1;
                Matrix = rotated;
            }
        }

        private bool IsValidMatrix(int[,] mat, int testX, int testY, int[,] board, int width, int height)
        {
            int rows = mat.GetLength(0);
            int cols = mat.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (mat[r, c] != 0)
                    {
                        int nx = testX + c;
                        int ny = testY + r;
                        if (nx < 0 || nx >= width || ny >= height)
                            return false;
                        if (ny >= 0 && board[ny, nx] != 0)
                            return false;
                    }
                }
            }
            return true;
        }
    }

    // I미노 (회전 가능)
    public class IMino : RollableBlock
    {
        public IMino() : base("■", ConsoleColor.Cyan, new int[,]
        {
            { 0, 0, 0, 0 },
            { 1, 1, 1, 1 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 }
        }, 1) { }
    }

    // 정사각형 O미노 (회전 불필요 -> IRollable 미구현)
    public class OMino : Block
    {
        public OMino() : base("■", ConsoleColor.Yellow, new int[,]
        {
            { 1, 1 },
            { 1, 1 }
        }, 2) { }
    }

    // T미노 (회전 가능)
    public class TMino : RollableBlock
    {
        public TMino() : base("■", ConsoleColor.Magenta, new int[,]
        {
            { 0, 1, 0 },
            { 1, 1, 1 },
            { 0, 0, 0 }
        }, 3) { }
    }

    // L미노 (회전 가능)
    public class LMino : RollableBlock
    {
        public LMino() : base("■", ConsoleColor.DarkYellow, new int[,]
        {
            { 0, 0, 1 },
            { 1, 1, 1 },
            { 0, 0, 0 }
        }, 4) { }
    }

    // 특수 블록: WeakPillar (위에 블록이 일정 수치(3개) 이상 쌓이면 무너지며 해당 줄 삭제)
    public class WeakPillar : RollableBlock
    {
        public const int CollapseThreshold = 3;

        public WeakPillar() : base("▒", ConsoleColor.Red, new int[,]
        {
            { 1 },
            { 1 }
        }, 9) { }

        public override void OnPlaced(int[,] board, ConsoleColor[,] colorBoard, bool[,] weakBoard, int width, int height)
        {
            base.OnPlaced(board, colorBoard, weakBoard, width, height);

            int rows = Matrix.GetLength(0);
            int cols = Matrix.GetLength(1);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (Matrix[r, c] != 0)
                    {
                        int bx = X + c;
                        int by = Y + r;
                        if (by >= 0 && by < height && bx >= 0 && bx < width)
                        {
                            weakBoard[by, bx] = true;
                        }
                    }
                }
            }
        }

        // 위에 일정 수치(CollapseThreshold) 이상 블록이 쌓이면 무너지며 해당 줄 삭제
        public static int Collapse(int[,] board, ConsoleColor[,] colorBoard, bool[,] weakBoard, int width, int height)
        {
            int collapsedLines = 0;

            for (int y = height - 1; y >= 0; y--)
            {
                bool shouldCollapse = false;

                for (int x = 0; x < width; x++)
                {
                    if (weakBoard[y, x])
                    {
                        int stackedAbove = 0;
                        for (int aboveY = y - 1; aboveY >= 0; aboveY--)
                        {
                            if (board[aboveY, x] != 0)
                                stackedAbove++;
                            else
                                break;
                        }

                        if (stackedAbove >= CollapseThreshold)
                        {
                            shouldCollapse = true;
                            break;
                        }
                    }
                }

                if (shouldCollapse)
                {
                    for (int moveY = y; moveY > 0; moveY--)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            board[moveY, x] = board[moveY - 1, x];
                            colorBoard[moveY, x] = colorBoard[moveY - 1, x];
                            weakBoard[moveY, x] = weakBoard[moveY - 1, x];
                        }
                    }
                    for (int x = 0; x < width; x++)
                    {
                        board[0, x] = 0;
                        colorBoard[0, x] = ConsoleColor.Black;
                        weakBoard[0, x] = false;
                    }

                    collapsedLines++;
                    y++; // 내려온 줄 재검사
                }
            }

            return collapsedLines;
        }
    }

    // 게임 필드 및 상태 변수
    private const int Width = 10;
    private const int Height = 20;
    private int[,] board = new int[Height, Width];
    private ConsoleColor[,] colorBoard = new ConsoleColor[Height, Width];
    private bool[,] weakBoard = new bool[Height, Width];

    private Block currentBlock;
    private Random random = new Random();
    private int spawnCount = 0;
    private int score = 0;
    private bool isGameOver = false;
    private string statusMessage = "시작! (3번째마다 특수 블록 등장)";

    public static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.CursorVisible = false;
        TetrisGame game = new TetrisGame();
        game.Run();
    }

    public void Run()
    {
        SpawnBlock();
        DateTime lastFall = DateTime.Now;
        int fallIntervalMs = 450;

        while (!isGameOver)
        {
            // 1. 입력 (Input)
            HandleInput();

            // 2. 갱신 (Update)
            if ((DateTime.Now - lastFall).TotalMilliseconds >= fallIntervalMs)
            {
                Update();
                lastFall = DateTime.Now;
            }

            // 3. 렌더링 (Render)
            Render();
            Thread.Sleep(30);
        }

        Console.SetCursorPosition(0, Height + 5);
        Console.ResetColor();
        Console.WriteLine($"게임 오버! 최종 점수: {score}");
        Console.CursorVisible = true;
    }

    // 블록 생성 (확정적으로 3번째 블록마다 특수 블록 WeakPillar 등장)
    private void SpawnBlock()
    {
        spawnCount++;

        if (spawnCount % 3 == 0)
        {
            currentBlock = new WeakPillar();
            statusMessage = "[특수 블록] WeakPillar 등장! 위에 3칸 쌓이면 붕괴";
        }
        else
        {
            int type = random.Next(4);
            switch (type)
            {
                case 0: currentBlock = new IMino(); break;
                case 1: currentBlock = new OMino(); break;
                case 2: currentBlock = new TMino(); break;
                default: currentBlock = new LMino(); break;
            }
            statusMessage = $"다음 특수 블록까지: {3 - (spawnCount % 3)}개";
        }

        if (!currentBlock.CanMove(0, 0, board, Width, Height))
        {
            isGameOver = true;
        }
    }

    // 1. 입력 처리
    private void HandleInput()
    {
        while (Console.KeyAvailable)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            switch (key.Key)
            {
                case ConsoleKey.LeftArrow:
                    if (currentBlock.CanMove(-1, 0, board, Width, Height))
                        currentBlock.Move(-1, 0);
                    break;
                case ConsoleKey.RightArrow:
                    if (currentBlock.CanMove(1, 0, board, Width, Height))
                        currentBlock.Move(1, 0);
                    break;
                case ConsoleKey.DownArrow:
                    if (currentBlock.CanMove(0, 1, board, Width, Height))
                        currentBlock.Move(0, 1);
                    break;
                case ConsoleKey.UpArrow:
                    // IRollable 인터페이스를 구현한 블록만 회전 (OMino는 회전 안 함)
                    if (currentBlock is IRollable rollable)
                        rollable.Rotate(board, Width, Height);
                    break;
                case ConsoleKey.Spacebar:
                    while (currentBlock.CanMove(0, 1, board, Width, Height))
                        currentBlock.Move(0, 1);
                    LockAndSpawn();
                    break;
            }
        }
    }

    // 2. 상태 갱신
    private void Update()
    {
        if (currentBlock.CanMove(0, 1, board, Width, Height))
        {
            currentBlock.Move(0, 1);
        }
        else
        {
            LockAndSpawn();
        }
    }

    private void LockAndSpawn()
    {
        currentBlock.OnPlaced(board, colorBoard, weakBoard, Width, Height);

        // 특수 블록(WeakPillar) 붕괴 조건 검사 및 줄 삭제
        int collapsed = WeakPillar.Collapse(board, colorBoard, weakBoard, Width, Height);
        if (collapsed > 0)
        {
            score += collapsed * 150;
            statusMessage = $"WeakPillar 붕괴! {collapsed}줄 삭제 (+{collapsed * 150}점)";
        }

        // 일반 한 줄 완성 삭제 검사
        int cleared = ClearFullLines();
        if (cleared > 0)
        {
            score += cleared * 100;
        }

        SpawnBlock();
    }

    private int ClearFullLines()
    {
        int linesCleared = 0;

        for (int y = Height - 1; y >= 0; y--)
        {
            bool isFull = true;
            for (int x = 0; x < Width; x++)
            {
                if (board[y, x] == 0)
                {
                    isFull = false;
                    break;
                }
            }

            if (isFull)
            {
                for (int moveY = y; moveY > 0; moveY--)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        board[moveY, x] = board[moveY - 1, x];
                        colorBoard[moveY, x] = colorBoard[moveY - 1, x];
                        weakBoard[moveY, x] = weakBoard[moveY - 1, x];
                    }
                }
                for (int x = 0; x < Width; x++)
                {
                    board[0, x] = 0;
                    colorBoard[0, x] = ConsoleColor.Black;
                    weakBoard[0, x] = false;
                }

                linesCleared++;
                y++;
            }
        }

        return linesCleared;
    }

    // 3. 화면 렌더링
    private void Render()
    {
        Console.SetCursorPosition(0, 0);

        for (int y = 0; y < Height; y++)
        {
            Console.ResetColor();
            Console.Write("<!");

            for (int x = 0; x < Width; x++)
            {
                bool isCurrent = false;
                int relY = y - currentBlock.Y;
                int relX = x - currentBlock.X;

                if (relY >= 0 && relY < currentBlock.Matrix.GetLength(0) &&
                    relX >= 0 && relX < currentBlock.Matrix.GetLength(1) &&
                    currentBlock.Matrix[relY, relX] != 0)
                {
                    isCurrent = true;
                }

                if (isCurrent)
                {
                    Console.ForegroundColor = currentBlock.Color;
                    Console.Write(currentBlock.Shape + " ");
                }
                else if (board[y, x] != 0)
                {
                    Console.ForegroundColor = colorBoard[y, x];
                    Console.Write(weakBoard[y, x] ? "▒" : "■");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write(". ");
                }
            }

            Console.ResetColor();
            Console.WriteLine("!");
        }

        Console.ResetColor();
        Console.WriteLine("<!====================!>");
        Console.WriteLine($"점수: {score} | 블록 수: {spawnCount}                    ");
        Console.WriteLine($"상태: {statusMessage,-42}");
        Console.WriteLine("조작: ← → (이동), ↑ (회전), ↓ (소프트드롭), Space (하드드롭)");
    }
}
