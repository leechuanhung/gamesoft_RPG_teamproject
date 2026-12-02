using UnityEngine;

public class Player : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float runSpeed = 10f;
    public KeyCode runKey = KeyCode.LeftShift;
    public float jumpSpeed = 11f;
    // Backstep (K): a short hop away from where he faces, untouchable while it lasts.
    public const float DodgeLength = .3f, DodgeSpeed = 9f, DodgeCooldown = .7f;
    private float dodgeUntil;
    public bool Dodging => Time.time < dodgeUntil;
    public float DashRemaining => Mathf.Max(0f, dodgeUntil - Time.time);
    // A swing: he steps forward with the blow, and his feet are slowed while the sword is moving.
    private float lungeUntil, lungeSpeed;
    public float SlowUntil { get; set; }
    public const float SwingSlow = .4f;
    public void Lunge(int direction, float speed, float length) { lungeSpeed = direction * speed; lungeUntil = Time.time + length; }
    private int dodgeDir = 1;
    private bool backstepDodge;
    // W 돌진베기(지나가는 적을 벰, DashSlashAttack)와 Q 물러서기(베지 않음)를 가른다. 둘 다 Dodging이다.
    public bool DashSlashing => Dodging && !backstepDodge;
    // 스킬(Q·W) 이동인지: 그림은 대시 베기 모션 그대로, 피해는 Skills가 따로 줌
    private bool skillMove;
    public bool DashSlashDamage => DashSlashing && !skillMove;
    private float dashSpeed = DodgeSpeed;   // 대시 속도 (스킬마다 다르게 쓰기 위해)
    // Light straw sandals (JinaItems) quicken his walk and run until then.
    public const float HasteBoost = 1.35f;
    public float HasteUntil { get; set; }
    public bool Hasted => Time.time < HasteUntil;
    // ── 스테미너 ──
    public const int BaseMaxStamina = 100;                      // Lv.1 최대 스테미너
    public int MaxStamina { get; set; } = BaseMaxStamina;       // 레벨업마다 +5 (Combat.Level.cs)
    public const float BaseStaminaPerSecond = 5f;   // Lv.1 초당 회복량
    public float StaminaPerSecond { get; set; } = BaseStaminaPerSecond;   // 10레벨마다 +0.5 (Combat.Level.cs)
    public int Stamina { get; private set; } = BaseMaxStamina;
    private float staminaTimer;
    // 스테미너가 충분하면 amount만큼 깎고 true, 모자라면 깎지 않고 false
    // 스테미너를 amount만큼 채움 (최대치를 넘지 않음)
    public void RestoreStamina(int amount) { Stamina = Mathf.Min(MaxStamina, Stamina + amount); }
    public bool UseStamina(int amount)
    {
        if (Stamina < amount) return false;
        Stamina -= amount;
        return true;
    }
    // 개발자 치트(DevCheats): 스테미너를 가득 채운다.
    public void RefillStamina() { Stamina = MaxStamina; }
    // 달리기 속도 배율 (걷기 속도의 60%)
    public const float RunSpeedRate = 1.6f;
    private Rigidbody2D body;
    private BoxCollider2D hitbox;
    private float horizontal;
    private float jumpRequestedUntil;
    private Vector3 spawn;
    public int Facing { get; private set; } = 1;
    public bool CanMove { get; set; } = true;
    // Struck down: no control, but gravity still brings him to the ground.
    public bool Downed { get; set; }
    public bool IsGrounded { get; private set; }
    public bool IsRunning { get; private set; }
    public float HorizontalSpeed => body == null ? 0 : body.velocity.x;
    public float VerticalSpeed => body == null ? 0 : body.velocity.y;
    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[8];

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<BoxCollider2D>();
        spawn = transform.position;
    }

    void Update()
    {
        horizontal = Input.GetAxisRaw("Horizontal");
        if (!CanMove) { horizontal = 0; IsRunning = false; return; }
        if (!CanMove) { horizontal = 0; IsRunning = false; return; }
        // 0.2초마다 1씩 회복 (초당 5)
        if (Stamina < MaxStamina)
        {
            staminaTimer += Time.deltaTime;
            float step = 1f / (StaminaPerSecond * JinaItems.StaminaMultiplier(this));
            while (staminaTimer >= step && Stamina < MaxStamina) { staminaTimer -= step; Stamina++; }
        }
        else staminaTimer = 0;
        if (Dodging) { IsRunning = false; return; }
        if (Dodging) { IsRunning = false; return; }
        if (horizontal != 0) Facing = horizontal > 0 ? 1 : -1;
        IsRunning = horizontal != 0 && (Input.GetKey(runKey) || Input.GetKey(KeyCode.RightShift));
        if (Input.GetKeyDown(KeyCode.Space)) jumpRequestedUntil = Time.time + 0.12f;
        // 세상 밖으로 떨어지면 처음부터(R로 다시 시작하는 것은 게임 오버·결말 화면에서만, Combat)
        if (transform.position.y < -8f)
        {
            var combat = FindObjectOfType<Combat>();
            if (combat != null) combat.Restart();
            else Respawn();
        }
    }

    void FixedUpdate()
    {
        if (!CanMove) { body.velocity = Downed ? new Vector2(0, body.velocity.y) : Vector2.zero; return; }
        var filter = new ContactFilter2D();
        filter.SetLayerMask(1 << 8);
        filter.useTriggers = false;
        int count = hitbox.Cast(Vector2.down, filter, groundHits, 0.08f);
        bool grounded = false;
        float carry = 0;   // standing on the ferry boat, he moves with it
        for (int i = 0; i < count; i++)
            if (groundHits[i].normal.y > 0.65f)
            {
                grounded = true;
                var boat = groundHits[i].collider.GetComponent<FerryBoat>();
                if (boat != null) carry = boat.Velocity.x;
            }

        IsGrounded = grounded && body.velocity.y <= 0.1f;
        float walk = horizontal * (IsRunning ? moveSpeed * RunSpeedRate : moveSpeed) * (Hasted ? HasteBoost : 1) * (grounded && Time.time < SlowUntil ? SwingSlow : 1);
        if (Time.time < lungeUntil && grounded) walk += lungeSpeed;
        body.velocity = new Vector2(Dodging ? dodgeDir * dashSpeed : walk + carry, body.velocity.y);
        if (jumpRequestedUntil > Time.time && grounded && body.velocity.y <= 0.1f)
        {
            body.velocity = new Vector2(body.velocity.x, jumpSpeed);
            IsGrounded = false;
            jumpRequestedUntil = 0f;
        }
    }

    // 공격할 때 마우스 쪽으로 몸 돌리기
    public void Face(int dir) { if (dir != 0) Facing = dir > 0 ? 1 : -1; }

    // 스킬용 이동: dir 방향으로 length초 동안 speed 속도로 이동 (이동 중엔 Dodging = true)
    public void StartDash(int dir, float length, float speed, bool slashAttack = true)
    {
        // 물러서기는 기존 회피 모션을 사용하고 대시 참격 판정을 발생시키지 않는다.
        backstepDodge = !slashAttack;
        dodgeDir = dir > 0 ? 1 : -1;
        dashSpeed = speed;
        dodgeUntil = Time.time + length;
        IsRunning = false;
    }

    public void Respawn()
    {
        transform.position = spawn;
        body.velocity = Vector2.zero;

        jumpRequestedUntil = 0f;
        dodgeUntil = 0f;
        lungeUntil = 0f;
        SlowUntil = 0f;
        HasteUntil = 0f;
        Stamina = MaxStamina;
        staminaTimer = 0;

        backstepDodge = false;
        skillMove = false;

        IsGrounded = true;
        IsRunning = false;
        Facing = 1;
        CanMove = true;
        Downed = false;
    }

    // Back on his feet somewhere other than the spawn (the back hill checkpoint).
    public void RespawnAt(Vector2 position)
    {
        Respawn();
        transform.position = position;
    }

    public void SetSpawn(Vector2 position)
    {
        spawn = position;
        Respawn();
    }
}
