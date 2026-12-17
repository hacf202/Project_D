using UnityEngine;

namespace Project_D.Core
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SimpleSpriteStripAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _fps = 5f;
        [SerializeField] private bool _loop = true;

        private SpriteRenderer _spriteRenderer;
        private float _timer;
        private int _currentIndex;

        public Sprite[] Frames => _frames;
        public int FrameCount => _frames != null ? _frames.Length : 0;
        public float Fps => _fps;
        public bool Loop => _loop;
        public float TotalDuration => (_frames != null && _frames.Length > 0 && _fps > 0f) ? _frames.Length / _fps : 0f;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyFrame(0);
        }

        private void OnEnable()
        {
            ResetPlayback();
        }

        public void ResetPlayback()
        {
            _timer = 0f;
            _currentIndex = 0;
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyFrame(0);
        }

        private void Update()
        {
            if (_frames == null || _frames.Length <= 1 || _fps <= 0f) return;

            _timer += Time.deltaTime;
            float frameDuration = 1f / _fps;
            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                int nextIndex = _currentIndex + 1;
                if (nextIndex >= _frames.Length)
                {
                    if (!_loop) return;
                    nextIndex = 0;
                }
                ApplyFrame(nextIndex);
            }
        }

        private void ApplyFrame(int index)
        {
            if (_spriteRenderer == null || _frames == null || index < 0 || index >= _frames.Length) return;
            _currentIndex = index;
            if (_frames[index] != null)
            {
                _spriteRenderer.sprite = _frames[index];
            }
        }

        public void Configure(Sprite[] frames, float fps = 5f, bool loop = true)
        {
            _frames = frames;
            _fps = Mathf.Max(0.1f, fps);
            _loop = loop;
            _timer = 0f;
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyFrame(0);
        }
    }
}
