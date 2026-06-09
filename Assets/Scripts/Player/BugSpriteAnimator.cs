using UnityEngine;

namespace LittleBag.Player
{
    /// <summary>
    /// Простая покадровая анимация спрайтом БЕЗ Animator-контроллера.
    /// Читает состояние из BugController2D и проигрывает нужный набор кадров.
    /// Удобно, пока кадры рисуются: можно держать по одному кадру на состояние —
    /// анимация просто не будет "дёргаться", а позже добавишь кадры в массивы.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class BugSpriteAnimator : MonoBehaviour
    {
        private enum AnimState { Idle, Run, Jump, Fall }

        [Header("Кадры по состояниям (можно по 1 шт. на старте)")]
        public Sprite[] idleFrames;
        public Sprite[] runFrames;
        public Sprite[] jumpFrames;
        public Sprite[] fallFrames;

        [Header("Скорость анимации")]
        [Tooltip("Кадров в секунду")]
        public float framesPerSecond = 8f;

        [Tooltip("Порог скорости, выше которого считаем что жук бежит")]
        public float runThreshold = 0.1f;

        public BugController2D controller;

        private SpriteRenderer _sr;
        private AnimState _state = AnimState.Idle;
        private int _frameIndex;
        private float _timer;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (controller == null)
                controller = GetComponentInParent<BugController2D>();
        }

        private void Update()
        {
            if (controller == null) return;

            AnimState next = ResolveState();
            if (next != _state)
            {
                _state = next;
                _frameIndex = 0;
                _timer = 0f;
            }

            Advance();
        }

        private AnimState ResolveState()
        {
            var v = controller.Velocity;

            if (!controller.IsGrounded && !controller.IsClimbing)
            {
                return v.y > 0.01f ? AnimState.Jump : AnimState.Fall;
            }

            return Mathf.Abs(v.x) > runThreshold ? AnimState.Run : AnimState.Idle;
        }

        private Sprite[] CurrentFrames()
        {
            return _state switch
            {
                AnimState.Run => runFrames,
                AnimState.Jump => jumpFrames,
                AnimState.Fall => fallFrames,
                _ => idleFrames
            };
        }

        private void Advance()
        {
            var frames = CurrentFrames();
            // Фоллбэк на idle, если для состояния кадры не заданы
            if (frames == null || frames.Length == 0) frames = idleFrames;
            if (frames == null || frames.Length == 0) return;

            if (frames.Length > 1)
            {
                _timer += Time.deltaTime;
                float frameDuration = 1f / Mathf.Max(0.01f, framesPerSecond);
                while (_timer >= frameDuration)
                {
                    _timer -= frameDuration;
                    _frameIndex = (_frameIndex + 1) % frames.Length;
                }
            }
            else
            {
                _frameIndex = 0;
            }

            _sr.sprite = frames[Mathf.Clamp(_frameIndex, 0, frames.Length - 1)];
        }
    }
}
