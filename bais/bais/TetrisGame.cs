using System;
using System.Collections.Generic;
using System.Threading;

namespace ConsoleTetris
{
    // 하나의 클래스(TetrisGame) 안에 모든 인터페이스, 추상 클래스, 블록 클래스, 게임 루프(입력/갱신/렌더링) 구현
    public class TetrisGame
    {
        // 1. 회전 가능한 블록을 위한 인터페이스 (O미노 등 회전 불필요 블록과 분리)
        public interface IRollable
        {
            void Rotate();
        }

        // 2. 블록 추상 클래스: 공통 속성(모양, 색깔, 좌표, 2차원 형태)과 이동/낙하 기능 정의
        public abstract class Block
        {
            public string ShapeChar { get; protected set; }
            public ConsoleColor Color { get; protected set; }
            public int X { get; set; }
            public int Y { get; set; }
            public int[,] Matrix { get; protected set; }

            protected Block(string shapeChar, ConsoleColor color, int[,] matrix)
            {
                ShapeChar = shapeChar;
                Color = color;
                Matrix = matrix;
            }

            // 떨어질 수 있어야 한다 (1칸 하강)
            public void Fall()
            {
                Y++;
            }

            // 좌우 이동
            public void Move(int dx)
            {
                X += dx;
            }

            // 시계 방향 90도 회전 행렬 계산 (IRollable 구현체에서 활용)
            protected int[,] GetRotatedMatrix()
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
                return rotated;
            }

            public void SetMatrix(int[,] newMatrix)
            {
                Matrix = newMatrix;
            }
        }

        // 3. 일반 회전 가능 미노들 (I, T, L, J, S, Z) -> Block 상속 + IRollable 구현
        public class IMino : Block, IRollable
        {
            public IMino() : base("■", ConsoleColor.Cyan, new int[,]
            {
                { 0, 0, 0, 0 },
                { 1, 1, 1, 1 },
                { 0, 0, 0, 0 },
                { 0, 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        public class TMino : Block, IRollable
        {
            public TMino() : base("■", ConsoleColor.Magenta, new int[,]
            {
                { 0, 1, 0 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        public class LMino : Block, IRollable
        {
            public LMino() : base("■", ConsoleColor.DarkYellow, new int[,]
            {
                { 0, 0, 1 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        public class JMino : Block, IRollable
        {
            public JMino() : base("■", ConsoleColor.Blue, new int[,]
            {
                { 1, 0, 0 },
                { 1, 1, 1 },
                { 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        public class SMino : Block, IRollable
        {
            public SMino() : base("■", ConsoleColor.Green, new int[,]
            {
                { 0, 1, 1 },
                { 1, 1, 0 },
                { 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        public class ZMino : Block, IRollable
        {
            public ZMino() : base("■", ConsoleColor.Red, new int[,]
            {
                { 1, 1, 0 },
                { 0, 1, 1 },
                { 0, 0, 0 }
            }) { }

            public void Rotate() => SetMatrix(GetRotatedMatrix());
        }

        // 4. 정사각형(O미노): Block 상속 (회전할 수도 있으나 기본적으로 회전 불필요, 필요 시 IRollable 추가 가능)
        public class OMino : Block
        {
            public OMino() : base("■", ConsoleColor.Yellow, new int[,]
            {
                { 1, 1 },
                { 1, 1 }
            }) { }
        }

        // 5. 특수 블록 WeakPillar: 블록의 성질을 가지면서, 위에 블록이 일정 수치(WeightLimit) 이상 쌓이면 무너지며 해당 줄 삭제
        public class WeakPillar : Block, IRollable
        {
            public int WeightLimit { get; private set; }

            public WeakPillar(int weightLimit = 3) : base("◈", ConsoleColor.White, new int[,]
            {
                { 1 },
                { 1 }
            })
            {
                WeightLimit = weightLimit;
            }

            public void Rotate() => SetMatrix(GetRotatedMatrix());

            // 위에 쌓인 블록 수치가 한계치 이상이면 무너지며 해당 줄을 삭제
            public bool Collapse(BoardCell[,] board, int row, int width, int height)
            {
                int weightAbove = 0;
                for (int r = row - 1; r >= 0; r--)
                {
                    bool hasBlockInRow = false;
                    for (int c = 0; c < width; c++)
                    {
                        if (board[r, c].Occupied)
                        {
                            hasBlockInRow = true;
                            break;
                        }
                    }
                    if (hasBlockInRow) weightAbove++;
                    else break;
                }

                if (weightAbove >= WeightLimit)
                {
                    // 해당 줄 삭제 및 위쪽 줄 당기기
                    for (int r = row; r > 0; r--)
                    {
                        for (int c = 0; c < width; c++)
                        {
                            board[r, c] = board[r - 1, c];
                        }
                    }
                    for (int c = 0; c < width; c++)
                    {
                        board[0, c] = new BoardCell();
                    }
                    return true;
                }
                return false;
            }
        }

        // 보드 셀 데이터 구조
        public struct BoardCell
        {
            public bool Occupied;
            public string ShapeChar;
            public ConsoleColor Color;
            public WeakPillar PillarRef; // WeakPillar가 고정된 셀 추적
        }

        // 게임 설정 및 상태 변수
        private const int Width = 10;
        private const int Height = 20;
        private readonly BoardCell[,] _board = new BoardCell[Height, Width];
        private readonly Random _random = new Random();

        private Block _currentBlock;
        private int _score = 0;
        private bool _isGameOver = false;
        private DateTime _lastFallTime = DateTime.Now;
        private int _fallIntervalMs = 500;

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

            while (!_isGameOver)
            {
                // 1. 입력 (Input)
                HandleInput();

                // 2. 갱신 (Update)
                Update();

                // 3. 렌더링 (Render)
                Render();

                Thread.Sleep(30);
            }

            Console.SetCursorPosition(0, Height + 4);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"GAME OVER! 최종 점수: {_score}");
            Console.ResetColor();
            Console.CursorVisible = true;
        }

        // [입력] 키보드 조작 처리
        private void HandleInput()
        {
            while (Console.KeyAvailable)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);
                switch (keyInfo.Key)
                {
                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.A:
                        if (CanMove(_currentBlock, -1, 0, _currentBlock.Matrix))
                            _currentBlock.Move(-1);
                        break;

                    case ConsoleKey.RightArrow:
                    case ConsoleKey.D:
                        if (CanMove(_currentBlock, 1, 0, _currentBlock.Matrix))
                            _currentBlock.Move(1);
                        break;

                    case ConsoleKey.DownArrow:
                    case ConsoleKey.S:
                        if (CanMove(_currentBlock, 0, 1, _currentBlock.Matrix))
                        {
                            _currentBlock.Fall();
                            _lastFallTime = DateTime.Now;
                        }
                        break;

                    case ConsoleKey.UpArrow:
                    case ConsoleKey.W:
                        if (_currentBlock is IRollable rollable)
                        {
                            int[,] oldMatrix = _currentBlock.Matrix;
                            rollable.Rotate();
                            // 회전 시 벽이나 다른 블록과 겹치면 원복
                            if (!CanMove(_currentBlock, 0, 0, _currentBlock.Matrix))
                            {
                                _currentBlock.SetMatrix(oldMatrix);
                            }
                        }
                        break;

                    case ConsoleKey.Spacebar:
                        // 하드 드롭
                        while (CanMove(_currentBlock, 0, 1, _currentBlock.Matrix))
                        {
                            _currentBlock.Fall();
                        }
                        LockBlock();
                        break;
                }
            }
        }

        // [갱신] 중력 낙하, 고정, WeakPillar 붕괴, 줄 삭제 처리
        private void Update()
        {
            if ((DateTime.Now - _lastFallTime).TotalMilliseconds >= _fallIntervalMs)
            {
                if (CanMove(_currentBlock, 0, 1, _currentBlock.Matrix))
                {
                    _currentBlock.Fall();
                }
                else
                {
                    LockBlock();
                }
                _lastFallTime = DateTime.Now;
            }
        }

        // [렌더링] 콘솔 화면 출력
        private void Render()
        {
            Console.SetCursorPosition(0, 0);

            // 현재 보드 상태 복사 후 떨어지는 블록 합성
            BoardCell[,] displayBuffer = (BoardCell[,])_board.Clone();
            int rows = _currentBlock.Matrix.GetLength(0);
            int cols = _currentBlock.Matrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (_currentBlock.Matrix[r, c] == 1)
                    {
                        int bx = _currentBlock.X + c;
                        int by = _currentBlock.Y + r;
                        if (by >= 0 && by < Height && bx >= 0 && bx < Width)
                        {
                            displayBuffer[by, bx] = new BoardCell
                            {
                                Occupied = true,
                                ShapeChar = _currentBlock.ShapeChar,
                                Color = _currentBlock.Color
                            };
                        }
                    }
                }
            }

            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("┌" + new string('─', Width * 2) + "┐");

            for (int r = 0; r < Height; r++)
            {
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.Write("│");
                for (int c = 0; c < Width; c++)
                {
                    if (displayBuffer[r, c].Occupied)
                    {
                        Console.ForegroundColor = displayBuffer[r, c].Color;
                        Console.Write(displayBuffer[r, c].ShapeChar + " ");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.Write("· ");
                    }
                }
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.WriteLine("│");
            }

            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("└" + new string('─', Width * 2) + "┘");
            Console.ResetColor();
            Console.WriteLine($"점수: {_score}   |   [이동: ←→] [회전: ↑] [하강: ↓] [즉시낙하: Space]");
            Console.WriteLine("특수 블록(◈ WeakPillar): 위에 3줄 이상 쌓이면 무너지며 해당 줄 삭제!");
        }

        // 충돌 및 겹침 방지 검사
        private bool CanMove(Block block, int dx, int dy, int[,] testMatrix)
        {
            int rows = testMatrix.GetLength(0);
            int cols = testMatrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (testMatrix[r, c] == 1)
                    {
                        int nextX = block.X + c + dx;
                        int nextY = block.Y + r + dy;

                        // 벽 경계 체크
                        if (nextX < 0 || nextX >= Width || nextY >= Height)
                            return false;

                        // 천장 위쪽은 허용하되 보드 내 기존 블록과 겹치지 않는지 체크
                        if (nextY >= 0 && _board[nextY, nextX].Occupied)
                            return false;
                    }
                }
            }
            return true;
        }

        // 블록을 보드에 고정시키고 붕괴 및 줄 삭제 체크
        private void LockBlock()
        {
            int rows = _currentBlock.Matrix.GetLength(0);
            int cols = _currentBlock.Matrix.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (_currentBlock.Matrix[r, c] == 1)
                    {
                        int bx = _currentBlock.X + c;
                        int by = _currentBlock.Y + r;
                        if (by >= 0 && by < Height && bx >= 0 && bx < Width)
                        {
                            _board[by, bx] = new BoardCell
                            {
                                Occupied = true,
                                ShapeChar = _currentBlock.ShapeChar,
                                Color = _currentBlock.Color,
                                PillarRef = _currentBlock as WeakPillar
                            };
                        }
                    }
                }
            }

            CheckWeakPillarsCollapse();
            ClearFullLines();
            SpawnBlock();
        }

        // WeakPillar 위에 블록이 일정 수치(3줄) 쌓였는지 확인하고 붕괴(줄 삭제) 실행
        private void CheckWeakPillarsCollapse()
        {
            for (int r = Height - 1; r >= 0; r--)
            {
                for (int c = 0; c < Width; c++)
                {
                    if (_board[r, c].Occupied && _board[r, c].PillarRef != null)
                    {
                        bool collapsed = _board[r, c].PillarRef.Collapse(_board, r, Width, Height);
                        if (collapsed)
                        {
                            _score += 150;
                            // 줄이 당겨졌으므로 현재 행부터 다시 검사
                            r = Math.Min(Height - 1, r + 1);
                            break;
                        }
                    }
                }
            }
        }

        // 한 줄을 채울 시 사라진다
        private void ClearFullLines()
        {
            int linesCleared = 0;
            for (int r = Height - 1; r >= 0; r--)
            {
                bool isFull = true;
                for (int c = 0; c < Width; c++)
                {
                    if (!_board[r, c].Occupied)
                    {
                        isFull = false;
                        break;
                    }
                }

                if (isFull)
                {
                    linesCleared++;
                    for (int pullRow = r; pullRow > 0; pullRow--)
                    {
                        for (int c = 0; c < Width; c++)
                        {
                            _board[pullRow, c] = _board[pullRow - 1, c];
                        }
                    }
                    for (int c = 0; c < Width; c++)
                    {
                        _board[0, c] = new BoardCell();
                    }
                    r++; // 위에서 내려온 줄 재검사
                }
            }

            if (linesCleared > 0)
            {
                _score += linesCleared * 100;
            }
        }

        // 새 블록 생성
        private void SpawnBlock()
        {
            int type = _random.Next(8);
            switch (type)
            {
                case 0: _currentBlock = new IMino(); break;
                case 1: _currentBlock = new OMino(); break;
                case 2: _currentBlock = new TMino(); break;
                case 3: _currentBlock = new LMino(); break;
                case 4: _currentBlock = new JMino(); break;
                case 5: _currentBlock = new SMino(); break;
                case 6: _currentBlock = new ZMino(); break;
                default: _currentBlock = new WeakPillar(); break;
            }

            _currentBlock.X = Width / 2 - _currentBlock.Matrix.GetLength(1) / 2;
            _currentBlock.Y = 0;

            if (!CanMove(_currentBlock, 0, 0, _currentBlock.Matrix))
            {
                _isGameOver = true;
            }
        }
    }
}
