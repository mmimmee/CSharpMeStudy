using System;
using System.Collections.Generic;
using System.Threading;

namespace TetrisConsoleApp
{
    public class TetrisGame
    {
        // ==========================================
        // 1. 인터페이스 및 추상 클래스 정의
        // ==========================================

        // 회전 가능한 블록을 위한 인터페이스 (정사각형 O미노는 제외)
        public interface IRollable
        {
            void Rotate(int[,] board);
        }

        // 모든 블록의 공통 요소를 담은 추상 클래스
        public abstract class Block
        {
            public string ShapeChar { get; protected set; }
            public ConsoleColor Color { get; protected set; }
            public int X { get; set; }
            public int Y { get; set; }
            public int[,] Matrix { get; protected set; }
            public int BlockId { get; protected set; }

            protected Block(string shapeChar, ConsoleColor color, int[,] matrix, int blockId)
            {
                ShapeChar = shapeChar;
                Color = color;
                Matrix = matrix;
                BlockId = blockId;
                X = 3;
                Y = 0;
            }

            // 떨어질 수 있어야 한다
            public bool MoveDown(int[,] board)
            {
                if (CanMove(X, Y + 1, Matrix, board))
                {
                    Y++;
                    return true;
                }
                return false;
            }

            public void MoveLeft(int[,] board)
            {
                if (CanMove(X - 1, Y, Matrix, board))
                    X--;
            }

            public void MoveRight(int[,] board)
            {
                if (CanMove(X + 1, Y, Matrix, board))
                    X++;
            }

            // 겹치지 않는다 (벽 및 고정된 블록과의 충돌 검사)
            public static bool CanMove(int targetX, int targetY, int[,] targetMatrix, int[,] board)
            {
                int rows = targetMatrix.GetLength(0);
                int cols = targetMatrix.GetLength(1);
                int boardHeight = board.GetLength(0);
                int boardWidth = board.GetLength(1);

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (targetMatrix[r, c] != 0)
                        {
                            int newX = targetX + c;
                            int newY = targetY + r;

                            if (newX < 0 || newX >= boardWidth || newY >= boardHeight)
                                return false;

                            if (newY >= 0 && board[newY, newX] != 0)
                                return false;
                        }
                    }
                }
                return true;
            }
        }

        // ==========================================
        // 2. 구체 블록 클래스 (상속 및 인터페이스 구현)
        // ==========================================

        // 회전 가능한 기본 미노 (I, T, L, J, S, Z)
        public class StandardMino : Block, IRollable
        {
            public StandardMino(string shapeChar, ConsoleColor color, int[,] matrix, int blockId)
                : base(shapeChar, color, matrix, blockId) { }

            public void Rotate(int[,] board)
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

                // 벽 킥(Wall Kick) 보정 포함 회전 검사
                if (CanMove(X, Y, rotated, board))
                {
                    Matrix = rotated;
                }
                else if (CanMove(X - 1, Y, rotated, board))
                {
                    X -= 1;
                    Matrix = rotated;
                }
                else if (CanMove(X + 1, Y, rotated, board))
                {
                    X += 1;
                    Matrix = rotated;
                }
            }
        }

        // 정사각형 O미노 (회전 불필요 -> IRollable 미구현)
        public class OMino : Block
        {
            public OMino() : base("[]", ConsoleColor.Yellow, new int[,]
            {
                { 1, 1 },
                { 1, 1 }
            }, 2)
            {
                X = 4;
            }
        }

        // 특수 블록: WeakPillar (약한 기둥)
        // 블록의 모든 성질을 가지면서, 위에 블록이 일정 수치(3칸) 이상 쌓이면 무너지며 해당 줄을 삭제함
        public class WeakPillar : Block, IRollable
        {
            public const int WEAK_ID = 9;
            public const int COLLAPSE_THRESHOLD = 3;

            public WeakPillar() : base("{}", ConsoleColor.Red, new int[,]
            {
                { WEAK_ID },
                { WEAK_ID }
            }, WEAK_ID)
            {
                X = 4;
            }

            public void Rotate(int[,] board)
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

                if (CanMove(X, Y, rotated, board))
                {
                    Matrix = rotated;
                }
            }

            // 위에 블록이 일정 수치(COLLAPSE_THRESHOLD)만큼 쌓이면 무너지며 해당 줄 삭제
            public static int Collapse(int[,] board)
            {
                int height = board.GetLength(0);
                int width = board.GetLength(1);
                HashSet<int> rowsToDelete = new HashSet<int>();

                for (int r = 0; r < height; r++)
                {
                    for (int c = 0; c < width; c++)
                    {
                        if (board[r, c] == WEAK_ID)
                        {
                            int stackedAbove = 0;
                            for (int up = r - 1; up >= 0; up--)
                            {
                                if (board[up, c] != 0)
                                    stackedAbove++;
                                else
                                    break;
                            }

                            if (stackedAbove >= COLLAPSE_THRESHOLD)
                            {
                                rowsToDelete.Add(r);
                            }
                        }
                    }
                }

                if (rowsToDelete.Count == 0)
                    return 0;

                // 삭제 대상 줄을 아래에서부터 제거하고 위쪽 블록들을 내림
                List<int> sortedRows = new List<int>(rowsToDelete);
                sortedRows.Sort();

                foreach (int delRow in sortedRows)
                {
                    for (int r = delRow; r > 0; r--)
                    {
                        for (int c = 0; c < width; c++)
                        {
                            board[r, c] = board[r - 1, c];
                        }
                    }
                    for (int c = 0; c < width; c++)
                    {
                        board[0, c] = 0;
                    }
                }

                return sortedRows.Count;
            }
        }

        // ==========================================
        // 3. 게임 엔진 (상태, 입력, 갱신, 렌더링)
        // ==========================================

        private const int WIDTH = 10;
        private const int HEIGHT = 20;

        private int[,] board = new int[HEIGHT, WIDTH];
        private Block currentBlock;
        private Random random = new Random();
        private int spawnCount = 0;
        private int score = 0;
        private bool isGameOver = false;
        private string statusMessage = "게임 시작! (3번째 블록마다 특수기둥 등장)";

        private DateTime lastFallTime;
        private int fallIntervalMs = 500;

        // 렌더링 깨짐 방지를 위한 더블 버퍼링용 이전 프레임 저장
        private string[] prevScreenLines;
        private ConsoleColor[,] prevScreenColors;

        public static void Main(string[] args)
        {
            TetrisGame game = new TetrisGame();
            game.Run();
        }

        public void Run()
        {
            InitializeConsole();
            SpawnBlock();
            lastFallTime = DateTime.Now;

            // 초기 테두리 및 UI 정적 프레임 1회 출력
            DrawStaticFrame();

            while (!isGameOver)
            {
                HandleInput(); // 1. 입력
                Update();      // 2. 갱신
                Render();      // 3. 렌더링
                Thread.Sleep(25);
            }

            Console.SetCursorPosition(0, HEIGHT + 4);
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  [GAME OVER] 최종 점수: {score}점");
            Console.ResetColor();
            Console.WriteLine("  아무 키나 누르면 종료합니다...");
            Console.ReadKey(true);
        }

        private void InitializeConsole()
        {
            Console.CursorVisible = false;
            Console.Clear();
            try
            {
                if (Console.WindowWidth < 65 || Console.WindowHeight < 28)
                {
                    Console.SetWindowSize(65, 28);
                }
            }
            catch
            {
                // 일부 터미널(Windows Terminal 등)에서는 SetWindowSize 예외 발생 가능하므로 무시
            }
        }

        private void DrawStaticFrame()
        {
            Console.SetCursorPosition(0, 0);
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("  +--------------------+   [ TETRIS - WEAK PILLAR ]");
            for (int r = 0; r < HEIGHT; r++)
            {
                Console.Write("  |                    |");
                if (r == 1) Console.Write("   점수 (Score) : 0");
                else if (r == 3) Console.Write("   다음 특수기둥: 2개 후");
                else if (r == 5) Console.Write("   [조작 방법]");
                else if (r == 6) Console.Write("   <- / -> : 좌우 이동");
                else if (r == 7) Console.Write("   Up      : 블록 회전");
                else if (r == 8) Console.Write("   Down    : 빠르게 내리기");
                else if (r == 9) Console.Write("   Space   : 즉시 떨어뜨리기");
                else if (r == 10) Console.Write("   W 키    : 특수기둥 즉시 소환");
                else if (r == 12) Console.Write("   [특수 블록 규칙]");
                else if (r == 13) Console.Write("   {} (빨강): WeakPillar");
                else if (r == 14) Console.Write("   위에 블록이 3칸 쌓이면");
                else if (r == 15) Console.Write("   무너지면서 해당 줄 삭제!");
                Console.WriteLine();
            }
            Console.WriteLine("  +--------------------+");
            Console.WriteLine("  상태: " + statusMessage.PadRight(45));
        }

        private void SpawnBlock()
        {
            spawnCount++;

            // 3번째 블록마다 확정적으로 특수 블록(WeakPillar) 생성
            if (spawnCount % 3 == 0)
            {
                currentBlock = new WeakPillar();
                statusMessage = "주의! 특수 기둥(WeakPillar)이 등장했습니다!";
            }
            else
            {
                int type = random.Next(0, 7);
                switch (type)
                {
                    case 0: // I 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.Cyan, new int[,]
                        {
                            { 1, 1, 1, 1 }
                        }, 1);
                        break;
                    case 1: // O 미노 (회전 불가)
                        currentBlock = new OMino();
                        break;
                    case 2: // T 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.Magenta, new int[,]
                        {
                            { 0, 3, 0 },
                            { 3, 3, 3 }
                        }, 3);
                        break;
                    case 3: // L 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.DarkYellow, new int[,]
                        {
                            { 0, 0, 4 },
                            { 4, 4, 4 }
                        }, 4);
                        break;
                    case 4: // J 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.Blue, new int[,]
                        {
                            { 5, 0, 0 },
                            { 5, 5, 5 }
                        }, 5);
                        break;
                    case 5: // S 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.Green, new int[,]
                        {
                            { 0, 6, 6 },
                            { 6, 6, 0 }
                        }, 6);
                        break;
                    default: // Z 미노
                        currentBlock = new StandardMino("[]", ConsoleColor.DarkRed, new int[,]
                        {
                            { 7, 7, 0 },
                            { 0, 7, 7 }
                        }, 7);
                        break;
                }
            }

            if (!Block.CanMove(currentBlock.X, currentBlock.Y, currentBlock.Matrix, board))
            {
                isGameOver = true;
            }
        }

        // 1. 입력 처리
        private void HandleInput()
        {
            while (Console.KeyAvailable)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);
                switch (keyInfo.Key)
                {
                    case ConsoleKey.LeftArrow:
                        currentBlock.MoveLeft(board);
                        break;
                    case ConsoleKey.RightArrow:
                        currentBlock.MoveRight(board);
                        break;
                    case ConsoleKey.DownArrow:
                        if (currentBlock.MoveDown(board))
                            lastFallTime = DateTime.Now;
                        break;
                    case ConsoleKey.UpArrow:
                        if (currentBlock is IRollable rollable)
                        {
                            rollable.Rotate(board);
                        }
                        break;
                    case ConsoleKey.Spacebar:
                        while (currentBlock.MoveDown(board)) { }
                        LockAndCheckBoard();
                        lastFallTime = DateTime.Now;
                        break;
                    case ConsoleKey.W:
                        // 테스트용 특수 기둥 즉시 전환
                        currentBlock = new WeakPillar();
                        statusMessage = "[테스트] 특수 기둥(WeakPillar) 소환됨!";
                        break;
                }
            }
        }

        // 2. 게임 상태 갱신
        private void Update()
        {
            if ((DateTime.Now - lastFallTime).TotalMilliseconds >= fallIntervalMs)
            {
                if (!currentBlock.MoveDown(board))
                {
                    LockAndCheckBoard();
                }
                lastFallTime = DateTime.Now;
            }
        }

        private void LockAndCheckBoard()
        {
            // 현재 블록을 보드에 고정
            int rows = currentBlock.Matrix.GetLength(0);
            int cols = currentBlock.Matrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (currentBlock.Matrix[r, c] != 0)
                    {
                        int bx = currentBlock.X + c;
                        int by = currentBlock.Y + r;
                        if (by >= 0 && by < HEIGHT && bx >= 0 && bx < WIDTH)
                        {
                            board[by, bx] = currentBlock.BlockId;
                        }
                    }
                }
            }

            // 특수 블록(WeakPillar) 하중 붕괴 체크
            int collapsedLines = WeakPillar.Collapse(board);
            if (collapsedLines > 0)
            {
                score += collapsedLines * 150;
                statusMessage = $"[붕괴 발동!] 약한 기둥이 무너져 {collapsedLines}줄 삭제 (+{collapsedLines * 150}점)";
            }

            // 한 줄이 가득 찼을 때 삭제 처리
            int clearedLines = ClearFullLines();
            if (clearedLines > 0)
            {
                score += clearedLines * 100;
                statusMessage = $"{clearedLines}줄 완성 클리어! (+{clearedLines * 100}점)";
            }

            SpawnBlock();
        }

        private int ClearFullLines()
        {
            int cleared = 0;
            for (int r = HEIGHT - 1; r >= 0; r--)
            {
                bool isFull = true;
                for (int c = 0; c < WIDTH; c++)
                {
                    if (board[r, c] == 0)
                    {
                        isFull = false;
                        break;
                    }
                }

                if (isFull)
                {
                    cleared++;
                    for (int moveR = r; moveR > 0; moveR--)
                    {
                        for (int c = 0; c < WIDTH; c++)
                        {
                            board[moveR, c] = board[moveR - 1, c];
                        }
                    }
                    for (int c = 0; c < WIDTH; c++)
                    {
                        board[0, c] = 0;
                    }
                    r++; // 내려온 줄 다시 검사
                }
            }
            return cleared;
        }

        // 3. 화면 렌더링 (ASCII 2칸 고정폭 셀 사용으로 깨짐 방지)
        private void Render()
        {
            // 임시 렌더링 버퍼 생성
            int[,] renderGrid = new int[HEIGHT, WIDTH];
            Array.Copy(board, renderGrid, board.Length);

            if (currentBlock != null && !isGameOver)
            {
                int rows = currentBlock.Matrix.GetLength(0);
                int cols = currentBlock.Matrix.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (currentBlock.Matrix[r, c] != 0)
                        {
                            int bx = currentBlock.X + c;
                            int by = currentBlock.Y + r;
                            if (by >= 0 && by < HEIGHT && bx >= 0 && bx < WIDTH)
                            {
                                renderGrid[by, bx] = currentBlock.BlockId;
                            }
                        }
                    }
                }
            }

            // 게임 보드 내부만 정확히 커서 이동하여 갱신 (줄바꿈 밀림 방지)
            for (int r = 0; r < HEIGHT; r++)
            {
                Console.SetCursorPosition(3, r + 1);
                for (int c = 0; c < WIDTH; c++)
                {
                    int cell = renderGrid[r, c];
                    if (cell == 0)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.Write(" .");
                    }
                    else if (cell == WeakPillar.WEAK_ID)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("{}");
                    }
                    else
                    {
                        Console.ForegroundColor = GetColorById(cell);
                        Console.Write("[]");
                    }
                }
            }

            // 우측 정보창 갱신
            Console.ForegroundColor = ConsoleColor.White;
            Console.SetCursorPosition(43, 2);
            Console.Write($"{score}점      ");

            int remainToWeak = 3 - (spawnCount % 3);
            if (remainToWeak == 3) remainToWeak = 0;
            Console.SetCursorPosition(43, 4);
            Console.Write(remainToWeak == 0 ? "현재 기둥!  " : $"{remainToWeak}개 후     ");

            // 하단 상태 메시지 갱신
            Console.SetCursorPosition(8, HEIGHT + 2);
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write(statusMessage.PadRight(52));
            Console.ResetColor();
        }

        private ConsoleColor GetColorById(int id)
        {
            switch (id)
            {
                case 1: return ConsoleColor.Cyan;
                case 2: return ConsoleColor.Yellow;
                case 3: return ConsoleColor.Magenta;
                case 4: return ConsoleColor.DarkYellow;
                case 5: return ConsoleColor.Blue;
                case 6: return ConsoleColor.Green;
                case 7: return ConsoleColor.DarkRed;
                case WeakPillar.WEAK_ID: return ConsoleColor.Red;
                default: return ConsoleColor.Gray;
            }
        }
    }
}
