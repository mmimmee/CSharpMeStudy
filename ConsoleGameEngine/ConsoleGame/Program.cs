
// '상속'
// 내가 만들고 싶은 클래스
// abstract 추상 : 기능을 구현하지만 않으나 내용을 무조건 구현해야된다. = '약속' interface

abstract class BaseGame
{
    //입력 기능
    //갱신 기능
    //렌더링 기능

    abstract public void Input();
    abstract public void Update();
    abstract public void Rendering();
}

class myGameEngine : BaseGame
{
    // 화면이 밀려나는 문제를 해결
    // 
}