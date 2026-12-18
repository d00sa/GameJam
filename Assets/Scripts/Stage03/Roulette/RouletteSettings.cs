using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What an item does. Add a new effect here and handle it in <see cref="RouletteGame.UseItem"/>.</summary>
public enum RouletteItemEffect
{
    Peek,          // see whether the next one is "live"
    Heal,          // +1 life
    Eject,         // throw away the next one
    SkipTurn,      // the other side skips their next turn
    DoubleDamage,  // the next live one does 2 damage
    Invert,        // live <-> blank on the next one
}

[Serializable]
public sealed class RouletteItem
{
    public string name = "아이템";
    [TextArea] public string description = "";
    public RouletteItemEffect effect;

    public RouletteItem() { }
    public RouletteItem(string name, string description, RouletteItemEffect effect)
    {
        this.name = name;
        this.description = description;
        this.effect = effect;
    }
}

/// <summary>
/// Everything about the roulette's theme lives here: names, lines, numbers and items.
/// Particles: write 은(는) 이(가) 을(를) 과(와) 이었다(였다) 으로(로) and the right one is picked (see KoreanJosa).
/// Placeholders in the lines: {player} {opponent} {target} {shooter} {live} {blank} {life} {item} {count} {liveCount} {blankCount} {damage}
/// </summary>
[Serializable]
public sealed class RouletteSettings
{
    [Header("Names")]
    public string title = "룰렛";
    public string playerName = "나";
    public string opponentName = "교수님";
    [Tooltip("What gets loaded, e.g. 탄 / USB / 잔")]
    public string roundName = "탄";
    [Tooltip("The bad one")] public string liveName = "실탄";
    [Tooltip("The harmless one")] public string blankName = "공포탄";
    public string lifeName = "목숨";

    [Header("Numbers")]
    [Min(1)] public int playerLives = 4;
    [Min(1)] public int opponentLives = 4;
    [Min(2)] public int minRounds = 2;
    [Min(2)] public int maxRounds = 8;
    [Min(0)] public int itemsPerLoad = 2;
    [Min(0)] public int maxItems = 4;

    [Header("Menu")]
    public string aimAtOpponent = "{opponent}에게 쓴다";
    public string aimAtSelf = "나에게 쓴다";

    [Header("Lines")]
    [TextArea] public string intro = "{opponent}: 한 판 하지.";
    [TextArea] public string rules = "{live}에 맞으면 {life}이(가) 하나 줄어든다. 나에게 써서 {blank}이었다(였다)면 한 번 더!";
    [TextArea] public string loaded = "{live} {liveCount}개, {blank} {blankCount}개를 섞었다.";
    [TextArea] public string opponentThinking = "{opponent}은(는) 고민한다…";
    [TextArea] public string aims = "{shooter}은(는) {target}에게 썼다!";
    [TextArea] public string aimsSelf = "{shooter}은(는) 자기 자신에게 썼다!";
    [TextArea] public string hitPlayer = "{live}이었다(였다)! 나의 {life} -{damage}";
    [TextArea] public string hitOpponent = "{live}이었다(였다)! {opponent}의 {life} -{damage}";
    [TextArea] public string blankLine = "{blank}이었다(였다). 휴…";
    [TextArea] public string extraTurn = "{shooter}은(는) 한 번 더 한다!";
    [TextArea] public string skipped = "{target}은(는) 이번 차례를 쉰다.";
    [TextArea] public string usedItem = "{shooter}은(는) {item}을(를) 썼다.";
    [TextArea] public string win = "{opponent}의 {life}이(가) 다 떨어졌다! 이겼다!";
    [TextArea] public string lose = "내 {life}이(가) 다 떨어졌다…";

    [Header("Items")]
    public List<RouletteItem> items = new List<RouletteItem>
    {
        new RouletteItem("돋보기", "다음 것이 {live}인지 본다.", RouletteItemEffect.Peek),
        new RouletteItem("회복약", "{life} +1", RouletteItemEffect.Heal),
        new RouletteItem("버리기", "다음 것을 버린다.", RouletteItemEffect.Eject),
        new RouletteItem("수갑", "상대가 한 턴 쉰다.", RouletteItemEffect.SkipTurn),
        new RouletteItem("강화", "다음 {live} 피해 2배.", RouletteItemEffect.DoubleDamage),
        new RouletteItem("뒤집기", "다음 것의 {live}/{blank}을 바꾼다.", RouletteItemEffect.Invert),
    };
}
