using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BombTapper: MonoBehaviour
{
    public GameObject[] AllBox;

    public Sprite[] AllSprites;
    public GameObject CountPanel;

    public TextMeshProUGUI Count_Font;
    public int countdownValue;

    public TextMeshProUGUI Gold_Font;
    public int Gold;

    [Header("Particle Effects")]
    public GameObject goodParticlePrefab; // Assign particle for AllSprites[0]
    public GameObject badParticlePrefab;  // Assign particle for AllSprites[1]

    [Header("Life System")]
    public GameObject[] Hearts; // Drag the 3 heart images (Image, Image(1), Image(2)) here in the Inspector
    private int currentLives;

    // Track how many green boxes are left to click
    private int _greenBoxesRemaining;

    public AudioSource audioSource;
    public AudioClip RedClickSound, GreenClickSound, TimerSound, LastTimerSound;

    void Start()
    {
        for (int i = 0; i < AllBox.Length; i++)
        {
            Button btn = AllBox[i].GetComponent<Button>();

            if (btn != null)
            {
                btn.onClick.AddListener(() => Box_Obj(btn));
            }
        }

        // Start the very first countdown
        StartCoroutine(StartCountdown());
    }

    private IEnumerator StartCountdown()
    {
        Count_Font.text = "3";
        // Make sure the panel is visible every time the timer starts
        CountPanel.SetActive(true);
        countdownValue = 4;

        while (countdownValue >= 0)
        {
            yield return new WaitForSeconds(1f);
            countdownValue--;
            if (countdownValue >= 0)
            {
                if (countdownValue != 0)
                {
                    audioSource.PlayOneShot(TimerSound);
                    Count_Font.text = countdownValue.ToString();
                }
                else
                {
                    audioSource.PlayOneShot(LastTimerSound);
                    Count_Font.text = "LETS GO!";
                }

                // GAME FEEL: Add a punchy pop effect to the countdown timer each second
                Count_Font.transform.localScale = Vector3.one * 0.5f;
                Count_Font.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack);
            }
        }

        Start_Game();
    }

    public void Start_Game()
    {
        CountPanel.SetActive(false);
        _greenBoxesRemaining = Random.Range(30, 41);

        // Reset and show all hearts at the start of the game
        currentLives = Hearts.Length;

        for (int i = 0; i < Hearts.Length; i++)
        {

            Hearts[i].GetComponent<Image>().color = Color.white;
        }

        for (int i = 0; i < Hearts.Length; i++)
        {
            Hearts[i].transform.DOKill();
            Hearts[i].transform.localScale = new Vector3(1.35f, 1.35f, 1.35f);
            Hearts[i].SetActive(true);
        }

        ShuffleArray(AllBox);

        for (int i = 0; i < AllBox.Length; i++)
        {
            if (i < _greenBoxesRemaining)
            {
                AllBox[i].GetComponent<Image>().sprite = AllSprites[0];
            }
            else
            {
                Image objRenderer = AllBox[i].GetComponent<Image>();
                if (objRenderer != null)
                {
                    objRenderer.sprite = AllSprites[1];
                }
            }

            // GAME FEEL: Make the boxes pop into existence with a slight random delay for a cascading effect
            AllBox[i].transform.localScale = Vector3.zero;
            AllBox[i].transform.DOScale(Vector3.one, 0.35f).SetEase(Ease.OutBack).SetDelay(Random.Range(0f, 0.15f));

            countdownValue = 4;
        }
    }

    private void ShuffleArray(GameObject[] array)
    {
        for (int i = 0; i < array.Length; i++)
        {
            GameObject temp = array[i];
            int randomIndex = Random.Range(i, array.Length);
            array[i] = array[randomIndex];
            array[randomIndex] = temp;
        }
    }

    public void Box_Obj(Button btn)
    {
        if (btn.GetComponent<Image>().sprite == AllSprites[0] && btn.interactable)
        {
            audioSource.PlayOneShot(GreenClickSound);

            btn.interactable = false;

            Gold += 10;
            Gold_Font.text = Gold.ToString();

            // GAME FEEL: Punch the gold score text to make earning points feel rewarding
            Gold_Font.transform.DOKill(true); // Kill previous punch if clicking super fast
            Gold_Font.transform.DOPunchScale(Vector3.one * 0.3f, 0.2f, 10, 1);

            if (goodParticlePrefab != null)
            {
                // Instantiate as a child of the button's parent so it stays in the UI layer
                GameObject fx = Instantiate(goodParticlePrefab, btn.transform.position, Quaternion.identity, btn.transform.parent);
                Destroy(fx, 2f); // Automatically destroy the particle object after 2 seconds to save memory
            }

            _greenBoxesRemaining--;

            // GAME FEEL: Added 'Ease.InBack' so the button anticipates the shrink before snapping out of existence
            btn.transform.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack).OnComplete(() =>
            {
                if (_greenBoxesRemaining <= 0)
                {
                    RestartGame();
                }
            });
        }
        else if (btn.GetComponent<Image>().sprite == AllSprites[1] && btn.interactable)
        {
            audioSource.PlayOneShot(RedClickSound);

            if (Gold > 0)
            {
                Gold -= 5;
                Gold_Font.text = Gold.ToString();
            }

            // Prevent multiple clicks on the same red box from draining all lives at once
            btn.interactable = false;

            // GAME FEEL: Add negative feedback! Shake the button if the player accidentally clicks a red box
            btn.transform.DOComplete();
            btn.transform.DOShakeRotation(0.3f, new Vector3(0, 0, 15f), 10, 90f);

            if (badParticlePrefab != null)
            {
                // Instantiate as a child of the button's parent so it stays in the UI layer
                GameObject fx = Instantiate(badParticlePrefab, btn.transform.position, Quaternion.identity, btn.transform.parent);
                Destroy(fx, 2f); // Automatically destroy the particle object after 2 seconds to save memory
            }

            // Deduct a life
            currentLives--;

            // Animate the heart UI popping and turning gray
            if (currentLives >= 0 && currentLives < Hearts.Length)
            {
                // GAME FEEL: Pop animation for the heart before/while it turns gray
                Hearts[currentLives].transform.DOKill(true); // Kill any existing tweens to prevent glitching
                Hearts[currentLives].transform.DOPunchScale(Vector3.one * 0.5f, 0.3f, 10, 1);
                Hearts[currentLives].GetComponent<Image>().color = Color.gray;
            }

            // Check if game over
            if (currentLives <= 0)
            {
                // Adding a slight delay so the player can process the final heart breaking before reset
                Invoke(nameof(RestartGame), 0.1f);
            }
        }
    }

    private void RestartGame()
    {
        // Loop through all boxes and reset their visual state
        for (int i = 0; i < AllBox.Length; i++)
        {
            // Stop any leftover DOTween animations just to be safe
            AllBox[i].transform.DOKill();

            // Reset scale back to 1 and rotation back to 0 (in case a red box was shaking)
            AllBox[i].transform.localScale = Vector3.one;
            AllBox[i].transform.localRotation = Quaternion.identity;

            // Reset color
            Image img = AllBox[i].GetComponent<Image>();
            if (img != null)
            {
                img.sprite = AllSprites[1];
            }

            // Make sure they are clickable again for the next round
            Button btn = AllBox[i].GetComponent<Button>();
            if (btn != null)
            {
                btn.interactable = true;
            }
        }

        // Trigger the countdown coroutine again
        StartCoroutine(StartCountdown());
    }
}