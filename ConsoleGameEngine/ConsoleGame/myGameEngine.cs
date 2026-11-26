namespace ConsoleTetris
{
    class myGameEngine : BaseGame
    {
        // 화면이 밀려나는 문제를 해결하기 위한 스크린 버퍼 크기
        protected readonly int width;
        protected readonly int height;

        private char[,] screenBuffer;
        private char[,] prevBuffer;

        public myGameEngine(int width = 44, int height = 24)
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
}
