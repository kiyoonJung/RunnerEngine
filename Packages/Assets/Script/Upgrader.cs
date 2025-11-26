using UnityEngine;
using Firebase.Firestore;
using System.Collections.Generic;

// 이 스크립트는 업적 달성 조건을 체크하고, 달성 시 MailSender를 호출하여 보상을 지급합니다.
public class Upgrader : MonoBehaviour
{
    // 1. MailSender 인스턴스를 Inspector에서 연결해야 합니다.
    [Header("Dependencies")]
    public MailSender mailSender;

    // 2. 현재 로그인된 학생 ID (학번)
    private string currentStudentId;

    [Header("Achievement Keys (PlayerPrefs)")]
    // PlayerPrefs에 저장하여 중복 지급을 방지합니다.
    private const string ACHIEVEMENT_KEY_FIRST_GAME = "Achievement_FirstGame"; // 첫 게임 보상 (예시)
    private const string ACHIEVEMENT_KEY_SCORE_5 = "Achievement_Score_5";      // 5점 달성 업적
    private const string ACHIEVEMENT_KEY_SCORE_100 = "Achievement_Score_100";  // 100점 달성 업적
    private const string ACHIEVEMENT_KEY_SCORE_500 = "Achievement_Score_500";  // 500점 달성 업적
    private const string ACHIEVEMENT_KEY_INITIAL_CARPET = "Achievement_InitialCarpet"; // <--- [신규] 초기 카펫 지급 플래그

    [Header("Reward Item IDs (Inventory Keys)")]
    // MailSender를 통해 Firestore에 저장될 실제 보상 아이템의 고유 ID입니다.
    private const string REWARD_ITEM_WARM_CARPET = "WarmCarpet_001"; // <--- [신규] 카펫 아이템 ID

    void Start()
    {
        // 현재 로그인된 학번을 로드합니다.
        currentStudentId = PlayerPrefs.GetString("CurrentStudentId", null);

        if (mailSender == null)
        {
            Debug.LogError("[Upgrader] MailSender 컴포넌트가 Inspector에 연결되지 않았습니다. 업적 확인 불가.");
        }
        if (string.IsNullOrEmpty(currentStudentId))
        {
            // 로그인 매니저가 학번을 설정하지 않았을 경우 에러 로깅
            Debug.LogError("[Upgrader] 로그인된 학번 정보(CurrentStudentId)가 없어 업적 확인 불가.");
        }

        // --- [핵심 추가] 초기 카펫 보상 체크 및 지급 ---
        GrantInitialCarpetReward();

        // (테스트용) 첫 게임 보상도 Start에서 같이 체크합니다.
    }

    /// <summary>
    /// 현재 최고 점수를 확인하여 점수 기반 업적 달성 여부를 체크합니다.
    /// ScoreManager에서 최고 점수 갱신 시 호출됩니다.
    /// </summary>
    public void CheckScoreAchievements(int bestScore)
    {
        if (string.IsNullOrEmpty(currentStudentId) || mailSender == null)
        {
            return;
        }
        //// --- 업적 0: 5점 달성 ---
        //CheckAndGrantReward(
        //    bestScore,
        //    5,
        //    ACHIEVEMENT_KEY_SCORE_5,
        //    "업적 달성: 5점 돌파",
        //    "보상: 희귀 아이템 상자",
        //    REWARD_ITEM_RARE_BOX
        //);
        //// --- 업적 1: 100점 달성 ---
        //CheckAndGrantReward(
        //    bestScore,
        //    100,
        //    ACHIEVEMENT_KEY_SCORE_100,
        //    "업적 달성: 100점 돌파",
        //    "보상: 희귀 아이템 상자",
        //    REWARD_ITEM_RARE_BOX
        //);

        //// --- 업적 2: 500점 달성 ---
        //CheckAndGrantReward(
        //    bestScore,
        //    500,
        //    ACHIEVEMENT_KEY_SCORE_500,
        //    "업적 달성: 500점 마스터",
        //    "보상: 전설의 새 스킨",
        //    REWARD_ITEM_LEGENDARY_SKIN
        //);

        // 여기에 더 많은 점수 기반 업적을 추가할 수 있습니다.
    }

    /// <summary>
    /// 업적 달성 여부를 체크하고, 달성 시 보상을 지급하는 범용 함수
    /// </summary>
    /// <param name="currentValue">현재 최고 점수</param>
    /// <param name="targetValue">업적 달성 기준 점수</param>
    /// <param name="achievementKey">PlayerPrefs에 사용할 키</param>
    /// <param name="title">우편 제목</param>
    /// <param name="content">우편 내용</param>
    /// <param name="rewardItemId">지급할 보상 아이템의 고유 ID</param> 
    private void CheckAndGrantReward(int currentValue, int targetValue, string achievementKey, string title, string content, string rewardItemId)
    {
        // 1. 기준 점수 도달 확인
        if (currentValue >= targetValue)
        {
            // 2. 중복 지급 방지 체크 (PlayerPrefs 사용)
            if (PlayerPrefs.GetInt(achievementKey, 0) == 0)
            {
                // 3. MailSender를 통해 우편(보상)을 즉시 발송
                mailSender.SendMailDocument(
                    currentStudentId,
                    title,
                    content,
                    rewardItemId // MailSender에 rewardItemId 전달
                );

                // 4. 업적 달성 플래그를 저장하여 중복 지급을 방지
                PlayerPrefs.SetInt(achievementKey, 1);
                PlayerPrefs.Save();
                Debug.Log($"[Upgrader] {targetValue}점 달성 업적 보상 우편 발송 완료. 보상 ID: {rewardItemId}");
            }
        }
    }

    /// <summary>
    /// [신규] 플레이어에게 시작 시 제공되는 기본적인 "WarmCarpet" 보상을 지급합니다.
    /// </summary>
    public void GrantInitialCarpetReward()
    {
        if (string.IsNullOrEmpty(currentStudentId) || mailSender == null)
        {
            Debug.LogWarning("[Upgrader] 초기 카펫 보상 지급 불가: 학생 ID 또는 MailSender 누락.");
            return;
        }

        // 1. 이미 업적을 달성했는지 확인 (중복 지급 방지)
        if (PlayerPrefs.GetInt(ACHIEVEMENT_KEY_INITIAL_CARPET, 0) == 1)
        {
            // Debug.Log("[Upgrader] 이미 초기 카펫 보상을 받았습니다."); // 자주 출력되어 주석 처리
            return;
        }

        Debug.Log("[Upgrader] 초기 카펫 보상 우편 발송 시작.");

        // 2. MailSender를 통해 우편(보상)을 즉시 발송합니다.
        mailSender.SendMailDocument(
            currentStudentId,
            "초기 세트 가구 증정",
            "게임을 시작해주셔서 감사합니다. 로비에 배치할 따뜻한 카펫을 드립니다.",
            REWARD_ITEM_WARM_CARPET // <--- 카펫 아이템 ID 전달
        );

        // 3. 업적 달성 플래그를 로컬에 저장합니다.
        PlayerPrefs.SetInt(ACHIEVEMENT_KEY_INITIAL_CARPET, 1);
        PlayerPrefs.Save();

        Debug.Log("[Upgrader] 초기 카펫 보상 우편 발송 명령 완료.");
    }
}
