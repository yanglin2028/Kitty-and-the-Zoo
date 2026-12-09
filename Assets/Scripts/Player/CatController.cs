// ---------------------------------------------------------------------------
//  CatController.cs - Kitty herself.
//
//  The cat's body is the puzzle verb set from the 创意立项表:
//    walk / jump   - short legs, a 2.4 unit hop
//    crouch (S)    - squeeze through a drain pipe: the collider really shrinks
//    meow (Q)      - reveal what is hidden (handled by CatInteractor)
//    swipe (E)     - work the nearest switch (handled by CatInteractor)
//    flip (F)      - turn the world over; gravity and the whole level mirror
//  Because gravity can point either way, "up" is derived from physics rather
//  than assumed, and the sprite is flipped so the cat really does hang from
//  the ceiling of 异世界.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class CatController : MonoBehaviour
    {
        public LevelInstance Level;
        public WorldManager Worlds;

        Rigidbody2D _body;
        BoxCollider2D _collider;
        SpriteRenderer _renderer;
        CatInteractor _interactor;
        Animator _animator;

        float _xInput;
        float _coyote;
        float _jumpBuffer;
        float _flipCooldown;
        float _meowTimer;
        float _squash = 1f;
        float _landTimer;
        readonly SpriteAnim _anim = new SpriteAnim();
        string _animKey = "";
        bool _wasGrounded;
        bool _crouching;
        bool _controlEnabled = true;

        public bool Grounded { get; private set; }
        public bool Crouching { get { return _crouching; } }

        public float Up
        {
            get { return MirrorMath.UpSign(); }
        }

        public Vector2 Center
        {
            get { return new Vector2(transform.position.x, transform.position.y); }
        }

        public SpriteRenderer Renderer
        {
            get { return _renderer; }
        }

        public bool ControlEnabled
        {
            get { return _controlEnabled; }
            set
            {
                _controlEnabled = value;
                if (!value && _body != null) _body.velocity = new Vector2(0f, _body.velocity.y);
            }
        }

        // -------------------------------------------------------------------
        void Awake()
        {
            EnsureComponents();
        }

        /// <summary>Build the physics/render components.  Kept separate from Awake
        /// so the editor smoke test can set the cat up outside play mode, and
        /// written get-or-add so it is safe on a cat that came from the scene.</summary>
        public void EnsureComponents()
        {
            _body = GetComponent<Rigidbody2D>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody2D>();
            _body.gravityScale = 1f;
            _body.freezeRotation = true;
            _body.mass = 1f;
            _body.drag = 0f;
            _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _body.interpolation = RigidbodyInterpolation2D.Interpolate;

            _collider = GetComponent<BoxCollider2D>();
            if (_collider == null) _collider = gameObject.AddComponent<BoxCollider2D>();
            _collider.size = new Vector2(GameConfig.PlayerWidth, GameConfig.PlayerHeight);
            _collider.offset = Vector2.zero;

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null) _renderer = gameObject.AddComponent<SpriteRenderer>();
            if (_renderer.sprite == null) _renderer.sprite = SpriteBank.Get("cat_kitty_idle");
            _renderer.sortingOrder = 20;

            _interactor = GetComponent<CatInteractor>();
            if (_interactor == null) _interactor = gameObject.AddComponent<CatInteractor>();
            _interactor.Cat = this;

            // the idle / run / jump / fall state machine lives on an Animator that is
            // attached at runtime, so the baked scene needs no re-authoring
            _animator = GetComponent<Animator>();
            if (_animator == null) _animator = gameObject.AddComponent<Animator>();
            if (_animator.runtimeAnimatorController == null)
            {
                _animator.runtimeAnimatorController =
                    Resources.Load<RuntimeAnimatorController>("Animator/Cat");
            }
            if (_animator.runtimeAnimatorController == null) _animator.enabled = false;

            SyncSimulation();
        }

        public CatInteractor Interactor
        {
            get { return _interactor; }
        }

        /// <summary>Called when a level is torn down: stop the body right now instead
        /// of waiting for the next Update, so the cat cannot take a free-fall step on
        /// the frame the floor disappears.</summary>
        public void FreezeForMenu()
        {
            Level = null;
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_body != null)
            {
                _body.velocity = Vector2.zero;
                _body.angularVelocity = 0f;
                _body.simulated = false;
            }
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null) _renderer.enabled = false;
        }

        void Start()
        {
            SyncSimulation();
        }

        /// <summary>There is no level under the menu, so a live cat has nothing to
        /// stand on and would drop out of the picture the moment Play starts.  Keep
        /// the body asleep and the sprite hidden until a level adopts it.</summary>
        void SyncSimulation()
        {
            if (_body == null) _body = GetComponent<Rigidbody2D>();
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            bool live = Level != null && Level.Def != null;
            if (_body != null && _body.simulated != live) _body.simulated = live;
            if (_renderer != null) _renderer.enabled = live;
        }

        void Update()
        {
            SyncSimulation();
            if (_flipCooldown > 0f) _flipCooldown -= Time.deltaTime;
            if (_meowTimer > 0f) _meowTimer -= Time.deltaTime;
            if (_swipeTimer > 0f) _swipeTimer -= Time.deltaTime;
            if (_landTimer > 0f) _landTimer -= Time.deltaTime;

            if (Level == null || Level.Def == null) return;

            bool blocked = !_controlEnabled || GameManager.Instance == null ||
                           !GameManager.Instance.AcceptsGameplayInput;

            _xInput = blocked ? 0f : ReadHorizontal();

            if (!blocked)
            {
                HandleCrouch();
                HandleJumpInput();
                HandleFlipInput();
                HandleHotkeys();
            }
            else
            {
                SetCrouch(false);
            }

            UpdateSprite();
            UpdateSquash();
            CheckVoid();
        }

        void FixedUpdate()
        {
            if (Level == null) return;

            float up = Up;
            Grounded = CheckGrounded(up);
            RefreshCollider(up);

            if (Grounded) _coyote = GameConfig.CoyoteTime;
            else if (_coyote > 0f) _coyote -= Time.fixedDeltaTime;

            float targetSpeed = _xInput * GameConfig.MoveSpeed;
            if (_crouching) targetSpeed *= 0.55f;

            float accel = Grounded ? GameConfig.GroundAccel : GameConfig.AirAccel;
            float vx = Mathf.MoveTowards(_body.velocity.x, targetSpeed, accel * Time.fixedDeltaTime);

            float vy = _body.velocity.y;
            // clamp the fall so the flip does not turn into a rocket ride
            if (up > 0f && vy < -GameConfig.MaxFallSpeed) vy = -GameConfig.MaxFallSpeed;
            if (up < 0f && vy > GameConfig.MaxFallSpeed) vy = GameConfig.MaxFallSpeed;

            if (_jumpBuffer > 0f && _coyote > 0f)
            {
                _jumpBuffer = 0f;
                _coyote = 0f;
                vy = up * GameConfig.JumpSpeed;
                _squash = 0.72f;
                AudioBank.Play("jump", 0.7f, 1f + Random.Range(-0.06f, 0.06f));
            }

            _body.velocity = new Vector2(vx, vy);

            if (Grounded && !_wasGrounded && _landTimer <= 0f)
            {
                _squash = 1.22f;
                _landTimer = 0.12f;
                AudioBank.Play("land", 0.45f, 1f);
            }
            _wasGrounded = Grounded;
        }

        // -------------------------------------------------------------------
        //  input
        // -------------------------------------------------------------------
        /// <summary>Read the keyboard directly instead of through the Input
        /// Manager, so the project does not depend on any configured axes.</summary>
        static float ReadHorizontal()
        {
            float x = 0f;
            if (KeyBindings.Held(GameAction.Left)) x -= 1f;
            if (KeyBindings.Held(GameAction.Right)) x += 1f;
            return x;
        }

        void HandleJumpInput()
        {
            bool pressed = KeyBindings.Down(GameAction.Jump);
            if (pressed) _jumpBuffer = GameConfig.JumpBuffer;
            else if (_jumpBuffer > 0f) _jumpBuffer -= Time.deltaTime;

            bool released = KeyBindings.Up(GameAction.Jump);
            if (released)
            {
                float up = Up;
                float vy = _body.velocity.y;
                if (up > 0f && vy > 0f) _body.velocity = new Vector2(_body.velocity.x, vy * 0.45f);
                if (up < 0f && vy < 0f) _body.velocity = new Vector2(_body.velocity.x, vy * 0.45f);
            }
        }

        void HandleCrouch()
        {
            bool want = KeyBindings.Held(GameAction.Crouch);
            if (!want)
            {
                // only stand back up if there is room
                want = !HasHeadroom();
            }
            SetCrouch(want);
        }

        void SetCrouch(bool on)
        {
            _crouching = on;
        }

        /// <summary>Keep the collider's feet exactly where they are while the body
        /// changes height, and while gravity points the other way.</summary>
        void RefreshCollider(float up)
        {
            float h = _crouching ? GameConfig.CrouchHeight : GameConfig.PlayerHeight;
            Vector2 want = new Vector2(GameConfig.PlayerWidth, h);
            if (_collider.size != want) _collider.size = want;
            _collider.offset = new Vector2(0f, up * (h * 0.5f - GameConfig.PlayerHeight * 0.5f));
        }

        bool HasHeadroom()
        {
            float up = Up;
            Vector2 probe = Center + new Vector2(0f, up * (GameConfig.PlayerHeight * 0.5f + 0.02f));
            Vector2 size = new Vector2(GameConfig.PlayerWidth * 0.9f, 0.08f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(probe, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i] == _collider || hits[i].isTrigger) continue;
                return false;
            }
            return true;
        }

        void HandleFlipInput()
        {
            // Shift used to flip too, but it is the modifier for "turn the dial back",
            // so holding it to decrement a stone lock would flip the world as well.
            if (!KeyBindings.Down(GameAction.Flip)) return;
            TryFlip();
        }

        public bool TryFlip()
        {
            if (_flipCooldown > 0f || Worlds == null) return false;
            _flipCooldown = GameConfig.FlipCooldown;
            Worlds.Flip();
            return true;
        }

        void HandleHotkeys()
        {
            if (KeyBindings.Down(GameAction.Restart))
            {
                GameManager.Instance.RestartLevel();
            }
        }

        // -------------------------------------------------------------------
        //  physics helpers
        // -------------------------------------------------------------------
        bool CheckGrounded(float up)
        {
            float half = (_crouching ? GameConfig.CrouchHeight : GameConfig.PlayerHeight) * 0.5f;
            Vector2 feet = Center + new Vector2(0f, -up * (half - 0.05f));
            Vector2 size = new Vector2(GameConfig.PlayerWidth * 0.8f, 0.16f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(feet, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c == _collider || c.isTrigger) continue;
                return true;
            }
            return false;
        }

        void CheckVoid()
        {
            if (Level == null || Level.Def == null) return;
            Rect b = Level.Def.CameraBounds;
            float y = transform.position.y;
            float x = transform.position.x;
            if (Mathf.Abs(y) > GameConfig.VoidLimit || x < b.xMin - 6f || x > b.xMax + 6f)
            {
                if (GameManager.Instance != null) GameManager.Instance.PlayerFell();
            }
        }

        public void Teleport(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            if (_body != null)
            {
                _body.velocity = Vector2.zero;
                _body.position = position;
            }
        }

        // -------------------------------------------------------------------
        //  presentation
        // -------------------------------------------------------------------
        void UpdateSprite()
        {
            if (_renderer == null) return;

            // A single missed ground probe (tile seams, a frame of zero overlap) used
            // to flip the cat into its falling pose for one frame - which reads as the
            // "still stepping after landing" jitter.  Treat the cat as on the ground
            // while coyote time lasts and it is not really falling.
            float vyNow = _body != null ? _body.velocity.y : 0f;
            bool settled = Grounded || (_coyote > 0f && Mathf.Abs(vyNow) < 1.5f);
            float speedX = Mathf.Abs(_body != null ? _body.velocity.x : 0f);

            if (Mathf.Abs(_xInput) > 0.01f) _face = _xInput > 0f ? 1f : -1f;
            bool mirrorWorld = Worlds != null && Worlds.Mode == WorldMode.Mirror;

            // ---- the Animator owns idle / run / jump / fall -----------------
            // The one-shot poses (meow, swipe, crouch) take the renderer back for
            // their short lifetime, which is why the Animator is simply parked.
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                bool poseOverride = _meowTimer > 0f || _swipeTimer > 0f || _crouching;
                if (_animator.enabled == poseOverride) _animator.enabled = !poseOverride;
                if (!poseOverride)
                {
                    _animator.SetFloat("Speed", Mathf.Max(speedX,
                        Mathf.Abs(_xInput) > 0.05f ? 1.2f : 0f));
                    _animator.SetBool("Grounded", settled);
                    _animator.SetBool("Falling", vyNow * Up < -0.4f);
                    _renderer.flipY = mirrorWorld;
                    _animKey = "";
                    return;
                }
            }

            // ---- pick the state (also the no-Animator fallback) -------------
            string key;
            Sprite fallback;
            Sprite[] frames;
            float fps;
            bool loop;

            if (_meowTimer > 0f)
            {
                key = "meow"; fallback = SpriteBank.GetFirst("cat_kitty_meow", "cat_kitty_idle");
                frames = SpriteBank.Sequence("cat_kitty_meow", 2); fps = 7f; loop = false;
            }
            else if (_swipeTimer > 0f)
            {
                key = "swipe"; fallback = SpriteBank.GetFirst("cat_kitty_idle");
                frames = SpriteBank.Sequence("cat_kitty_swipe", 3); fps = 14f; loop = false;
            }
            else if (_crouching)
            {
                bool moving = Mathf.Abs(_body != null ? _body.velocity.x : 0f) > 0.5f;
                key = moving ? "crouchwalk" : "crouch";
                fallback = SpriteBank.GetFirst("cat_kitty_crouch", "cat_kitty_idle");
                frames = moving ? SpriteBank.Sequence("cat_kitty_crouch_walk", 4) : new Sprite[0];
                fps = 8f; loop = true;
            }
            else if (!settled)
            {
                float vy = _body != null ? _body.velocity.y : 0f;
                bool rising = vy * Up > 0.4f;
                bool falling = vy * Up < -0.4f;
                if (rising)
                {
                    key = "jumpup";
                    fallback = SpriteBank.GetFirst("cat_kitty_jump_up", "cat_kitty_jump", "cat_kitty_idle");
                }
                else if (falling)
                {
                    key = "jumpfall";
                    fallback = SpriteBank.GetFirst("cat_kitty_jump_fall", "cat_kitty_jump", "cat_kitty_idle");
                }
                else
                {
                    key = "jumppeak";
                    fallback = SpriteBank.GetFirst("cat_kitty_jump_peak", "cat_kitty_jump", "cat_kitty_idle");
                }
                frames = new Sprite[0]; fps = 6f; loop = false;
            }
            else if (Mathf.Abs(_xInput) > 0.05f ||
                     Mathf.Abs(_body != null ? _body.velocity.x : 0f) > 0.6f)
            {
                key = "walk";
                fallback = SpriteBank.GetFirst("cat_kitty_walk", "cat_kitty_idle");
                frames = SpriteBank.Sequence("cat_kitty_walk", 6);
                fps = Mathf.Lerp(6f, 14f,
                    Mathf.Abs(_body.velocity.x) / Mathf.Max(0.01f, GameConfig.MoveSpeed));
                loop = true;
            }
            else
            {
                key = "idle";
                fallback = SpriteBank.GetFirst("cat_kitty_idle");
                frames = SpriteBank.Sequence("cat_kitty_idle", 2);
                fps = 2.2f; loop = true;
            }

            // ---- advance ---------------------------------------------------
            if (key != _animKey)
            {
                _animKey = key;
                _anim.Set(frames, fps, loop);
            }
            else if (_anim.Playing)
            {
                _anim.Fps = fps;
            }
            _anim.Tick(Time.deltaTime);
            _renderer.sprite = _anim.Playing && _anim.Current != null ? _anim.Current : fallback;

            if (Mathf.Abs(_xInput) > 0.01f)
            {
                _face = _xInput > 0f ? 1f : -1f;
            }
            bool mirror = Worlds != null && Worlds.Mode == WorldMode.Mirror;
            _renderer.flipY = mirror;
        }

        float _swipeTimer;

        /// <summary>Play the paw-swipe animation (called when E does something).</summary>
        public void PlaySwipe()
        {
            _swipeTimer = 0.22f;
        }

        float _face = 1f;

        void UpdateSquash()
        {
            _squash = Ease.Damp(_squash, 1f, 12f, Time.deltaTime);
            float sx = _face * (2f - _squash);
            transform.localScale = new Vector3(sx, _squash, 1f);
        }

        public void PlayMeow()
        {
            _meowTimer = 0.4f;
            AudioBank.Play("meow", 0.9f, 1f + Random.Range(-0.05f, 0.05f));
        }

        public void ShowToast(string text, Color colour)
        {
            if (GameManager.Instance != null) GameManager.Instance.ShowToast(text, colour);
        }
    }
}
