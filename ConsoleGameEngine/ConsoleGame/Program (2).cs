using System;
using System.Threading;

namespace ConsoleGameEngine
{
    abstract class BaseGame
    {
        // 입력 기능
        abstract public void Input();
        // 갱신 기능
        abstract public void Update();
        // 렌더링 기능
        abstract public void Rendering();

        // 게임 루프 실행
        public void Run()
        {
            while (true)
            {
                Input();
                Update();
                Rendering();
                Thread.Sleep(33); // 약 30 FPS 유지
            }
        }
    }

    class myGameEngine : BaseGame
    {
        private int playerX = 10;
        private int playerY = 10;
        private const int Width = 40;
        private const int Height = 20;

        // 화면이 밀려나는 문제를 해결하기 위한 더블 버퍼링용 배열
        private char[,] screenBuffer;
        private char[,] prevBuffer;

        public myGameEngine()
        {
            Console.CursorVisible = false; // 커서 깜빡임 제거
            screenBuffer = new char[Height, Width];
            prevBuffer = new char[Height, Width];

            // 이전 버퍼를 널 문자로 초기화하여 첫 프레임 전체 렌더링 유도
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    prevBuffer[y, x] = '\0';
                }
            }

            Console.Clear();
        }

        public override void Input()
        {
            // 비동기 키 입력 처리 (키가 눌렸을 때만 반응하여 루프 블로킹 방지)
            if (Console.KeyAvailable)
            {
                ConsoleKeyInfo keyInfo = Console.ReadKey(true);
                switch (keyInfo.Key)
                {
                    case ConsoleKey.LeftArrow:
                    case ConsoleKey.A:
                        if (playerX > 1) playerX--;
                        break;
                    case ConsoleKey.RightArrow:
                    case ConsoleKey.D:
                        if (playerX < Width - 2) playerX++;
                        break;
                    case ConsoleKey.UpArrow:
                    case ConsoleKey.W:
                        if (playerY > 1) playerY--;
                        break;
                    case ConsoleKey.DownArrow:
                    case ConsoleKey.S:
                        if (playerY < Height - 2) playerY++;
                        break;
                    case ConsoleKey.Escape:
                        Console.CursorVisible = true;
                        Environment.Exit(0);
                        break;
                }
            }
        }

        public override void Update()
        {
            // 1. 백 버퍼(screenBuffer) 초기화 (테두리 및 빈 공간)
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (y == 0 || y == Height - 1 || x == 0 || x == Width - 1)
                        screenBuffer[y, x] = '#'; // 외벽
                    else
                        screenBuffer[y, x] = ' '; // 빈 공간
                }
            }

            // 2. 플레이어 위치 반영
            screenBuffer[playerY, playerX] = '@';
        }

        public override void Rendering()
        {
            // Console.Clear()를 쓰지 않고 커서 위치(SetCursorPosition)를 이동시켜
            // 이전 프레임(prevBuffer)과 달라진 부분만 덮어써서 화면 밀림 및 깜빡임 해결
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (screenBuffer[y, x] != prevBuffer[y, x])
                    {
                        Console.SetCursorPosition(x, y);
                        Console.Write(screenBuffer[y, x]);
                        prevBuffer[y, x] = screenBuffer[y, x];
                    }
                }
            }

            // 하단 안내 문구 출력 (고정 좌표 사용으로 스크롤 밀림 방지)
            Console.SetCursorPosition(0, Height);
            Console.Write("이동: 방향키 / WASD | 종료: ESC");
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            // 콘솔 창 크기 및 버퍼 크기를 맞춰 스크롤바 생성으로 인한 밀림 방지
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    Console.SetWindowSize(45, 23);
                    Console.SetBufferSize(45, 23);
                }
            }
            catch
            {
                // 일부 터미널 환경에서는 크기 조절이 제한될 수 있음
            }

            myGameEngine game = new myGameEngine();
            game.Run();
        }
    }
}
