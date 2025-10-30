using UnityEngine;

// 메뉴 이름 변경: Dialogue/Dialogue Data -> NpcText/Npc Text Data
[CreateAssetMenu(fileName = "New NpcText Data", menuName = "NpcText/Npc Text Data")]
public class NpcTextData : ScriptableObject
{
    // 내용은 동일하게 유지
    public string[] names;
    [TextArea(3, 10)]
    public string[] sentences;
}