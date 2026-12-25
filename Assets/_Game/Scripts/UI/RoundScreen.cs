using Game.Combat;
using Game.Player;
using Game.Sounds;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>The score, who won the round, and the fade that hides everyone moving back to their spawn.</summary>
    public class RoundScreen : MonoBehaviour
    {
        const float CloseTime = 0.3f, CoveredTime = 0.5f, BannerFade = 0.5f;

        [SerializeField] RoundManager rounds;
        [SerializeField] ScreenTransition transition;
        [SerializeField] GameObject scoreBoard;
        [SerializeField] TMP_Text yourScore, theirScore;

        [Header("Result")]
        [SerializeField] CanvasGroup banner;
        [SerializeField] TMP_Text resultText;
        [SerializeField] Color wonColor = new(0.84f, 0.81f, 0.74f);
        [SerializeField] Color lostColor = new(0.62f, 0.12f, 0.1f);

        [Header("Sound")]
        [SerializeField] SoundCue wonSound;
        [SerializeField] SoundCue lostSound, startSound;

        bool roundOver, curtainStarted;
        float overSince;

        void OnDisable()
        {
            roundOver = false;
            banner.alpha = 0f;
        }

        void Update()
        {
            int yours = 0, theirs = 0;
            bool youLive = false;
            foreach (NetworkPlayer player in NetworkPlayer.All)
            {
                if (player.IsYou)
                {
                    yours = player.Score;
                    youLive = player.Health.IsAlive;
                }
                else theirs = player.Score;
            }
            scoreBoard.SetActive(NetworkPlayer.All.Count > 1);
            yourScore.text = yours.ToString();
            theirScore.text = theirs.ToString();

            if (SomeoneIsDead() && !roundOver) Begin(youLive);
            else if (roundOver && !SomeoneIsDead() && NetworkPlayer.All.Count > 1) startSound.Play();
            roundOver = SomeoneIsDead();
            ShowBanner();

            if (roundOver && !curtainStarted && !transition.IsBusy
                && Time.time >= overSince + rounds.Pause - CloseTime - CoveredTime)
            {
                curtainStarted = true;
                // Every round gives one point, so the score also says which round comes next.
                transition.Run(null, until: () => !SomeoneIsDead(), title: $"Round {yours + theirs + 1}", closeTime: CloseTime);
            }
        }

        /// <summary>A round is over while anyone is dead. If that's not you, you won.</summary>
        static bool SomeoneIsDead()
        {
            foreach (NetworkPlayer player in NetworkPlayer.All)
                if (!player.Health.IsAlive) return true;
            return false;
        }

        void Begin(bool won)
        {
            overSince = Time.time;
            curtainStarted = false;
            (won ? wonSound : lostSound).Play();
            resultText.text = won ? "Round won" : "You died";
            resultText.color = won ? wonColor : lostColor;
        }

        void ShowBanner()
        {
            float age = Time.time - overSince;
            banner.alpha = Mathf.MoveTowards(banner.alpha, roundOver && age > 0.25f ? 1f : 0f, Time.deltaTime / BannerFade);
        }
    }
}
