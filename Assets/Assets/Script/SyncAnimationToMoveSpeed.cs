using UnityEngine;

[RequireComponent(typeof(Animator))] // Animator가 필수임을 명시
public class SyncAnimationToGameSpeed : MonoBehaviour
{
    private Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // Move.cs가 호출할 수 있도록 public으로 변경
    public void UpdateAnimationSpeed(float currentGameSpeed, float baseGameSpeed)
    {
        if (animator == null) return;
        
        // 기본 속도 대비 현재 속도의 비율을 계산
        float speedMultiplier = currentGameSpeed / baseGameSpeed;
        
        // 애니메이터의 재생 속도에 적용
        animator.speed = speedMultiplier;
    }

    // --- [추가] Move.cs에 자신을 등록/제거하는 로직 ---
    void OnEnable()
    {
        // 이 오브젝트가 활성화될 때 Move.cs의 리스트에 자신을 등록
        Move.RegisterAnimator(this);
    }

    void OnDisable()
    {
        // 이 오브젝트가 비활성화되거나 파괴될 때 리스트에서 자신을 제거
        Move.UnregisterAnimator(this);
    }
    // ---
}