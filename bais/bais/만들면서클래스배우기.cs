using System;
using System.Collections.Generic;
using System.Text;

// 추상 클래스, 공통적인 기능들을 모두 뺀다
// 블록이 공통적으로 가져야 할 요소
// 회전, 떨어질 수 있어야 한다, 한줄을 채울 시 사라진다, 겹치지 않는다
// 블럭 - 색깔, 모양

// I미노 is 블록 -> 상속
// 정사각형 -> 회전을 할 수도 있다. -> 회전 가능한 IROllable 인터페이스



class 블록
{
    public string shape = "@";

    public 블록(string shape)
    {
        this.shape = shape;
    }
}

// 블록의 모든 성질을 가지면서 새로운 독특한 기능을 가진 블럭
// 위에 블럭이 일정 수치만큼 쌓이면 무너지며 해당 줄 삭제

class WeakPliar : 블록
{
    public WeakPliar(string shape) : base(shape)
    {
        public void colapse(string shape) {
    }
}
//입력, 갱신, 렌더링을 구현해서 만들어야 한다.
//C# 코드로 만드는데, 하나의 클래스 안에 모두 만들고 이 파일을 다운로드 받을 수 있게 만들어야 한다.
//테트리스 게임이 실행될 수 있게 만들어라