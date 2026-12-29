using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class LetterLogicScript : MonoBehaviour {

    // Module ID
    static int _moduleIDCounter = 1;
    int _moduleID;

    // Unity Things
    public KMAudio Audio;
    public KMBombInfo Bomb;
    public KMBombModule Module;
    public KMRuleSeedable RuleSeedable;

    public GameObject fullModule;
    public GameObject fourteenSegmentDisplay;
    public GameObject timer;
    public KMSelectable falseButton;
    public KMSelectable trueButton;
    public TextAsset manualAsset;
    public Material[] segmentMaterials = new Material[2];
    public TextMesh colorblindText;

    public KMColorblindMode colorblindMode;

    // IEnumerators
    private Coroutine initializeDisplay;
    private Coroutine flashDisplay;
    private Coroutine grayDisplay;
    private Coroutine activateModule;
    private Coroutine elapseTime;

    // Module Text
    private string manualWithSpaces;
    private string finalManual;
    
    // Colors
    private static readonly string[] colorNames = "Red,Orange,Yellow,Green,Jade,Cyan,Blue,Violet,Magenta,Rose".Split(',');
    private Dictionary<string, Color> colors = colorNames.Select((n, i) => new
    {
        Name = n,
        Color = Color.HSVToRGB(Enumerable.Range(0, 12).Where(x => x != 3 && x != 7).ElementAt(i) / 12f, 1, 1)
    }).ToDictionary(x => x.Name, x => x.Color);

    // Segments
    private Dictionary<char, string> segmentDisplays = new Dictionary<char, string>()
    {
        {'0',"11001100110011"},
        {'1',"00000100000010"},
        {'2',"10000111100001"},
        {'3',"10000111000011"},
        {'4',"01000111000010"},
        {'5',"11000011000011"},
        {'6',"11000011100011"},
        {'7',"11000100000010"},
        {'8',"11000111100011"},
        {'9',"11000111000011"},
        {'A',"11000111100010"},
        {'B',"10010101001011"},
        {'C',"11000000100001"},
        {'D',"10010100001011"},
        {'E',"11000011100001"},
        {'F',"11000011100000"},
        {'G',"11000001100011"},
        {'H',"01000111100010"},
        {'I',"10010000001001"},
        {'J',"00000100100011"},
        {'K',"01001010100100"},
        {'L',"01000000100001"},
        {'M',"01101100100010"},
        {'N',"01100100100110"},
        {'O',"11000100100011"},
        {'P',"11000111100000"},
        {'Q',"11000100100111"},
        {'R',"11000111100100"},
        {'S',"11100011000111"},
        {'T',"10010000001000"},
        {'U',"01000100100011"},
        {'V',"01001000110000"},
        {'W',"01000100110110"},
        {'X',"00101000010100"},
        {'Y',"00101000001000"},
        {'Z',"10001000010001"},
    };

    // Boolean Determinator
    private BooleanDeterminator booleanDeterminator;
    
    // Current Displays
    private string nextDisplayColor, currentDisplayColor = "";
    private char nextDisplayLetter, currentDisplayLetter = ' ';

    // Twitch Plays API
    private IDictionary<string, object> tpAPI;

    // Other Private Variables
    private int startDayOfMonth = DateTime.Now.Day; // When was the bomb activated?
    private int startMinutes; // What was the bomb's starting time?
    private List<int> colorNumArray; // What is the number array obtained via ruleseed?
    private int currentPosition; // What index is the starting position?
    private int streak = 0; // How many correct button press have we had in a row without striking?
    private string previousColoredLetters = "";
    private string previousLetters = ""; // What were the previous letters that appeared on the module?
    private bool isSpaceNextOld; // Is there a space after the current character?
    private bool isSpaceNextNew; // Is there a space after the current character?

    private bool isInteractable = false; // Is the module interactable?
    private bool willStrikeOnInteraction = false; // Will the module strike when interacted with?
    private bool isLetterGray = false; // Is the displayed letter colored gray?
    private bool isSubmissionMode = false; // Is a number showing on the display?

    private float elapsed = 0f; // How much time has been elapsed?
    private KMAudio.KMAudioRef activationSound; // Stoppable sound during submission

    private List<bool> inputArray = new List<bool>();
    private List<bool> submissionArray = new List<bool>();

    private void Awake()
    {
        _moduleID = _moduleIDCounter++;
        falseButton.OnInteract += delegate()
        {
            PressButton(false);
            return false;
        };
        trueButton.OnInteract += delegate ()
        {
            PressButton(true);
            return false;
        };

        Module.OnActivate += delegate
        {
            startMinutes = (int)(Bomb.GetTime() / 60);
            StartModule();
        };
    }

    private void PressButton(bool buttonBoolean)
    {
        Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
        (buttonBoolean ? trueButton : falseButton).AddInteractionPunch(0.1f);

        if (willStrikeOnInteraction)
        {
            streak = 0;
            Debug.LogFormat("[Letter Logic #{0}] You attempted to interact with the module while the gray letter was flashing! Strike.", _moduleID);
            Module.HandleStrike();
            return;
        }
        if (!isInteractable) return;

        bool intendedResult;
        char prevLetter = previousLetters.Length == 0 ? '?' : previousLetters.Last();
        string previousLettersSinceLastStrike = previousLetters.Length == 0 ? "" : previousLetters.Substring(previousLetters.Length - streak);
        switch (currentDisplayColor)
        {
            case "Red": intendedResult = booleanDeterminator.GetRedBoolean(currentDisplayLetter); break;
            case "Orange": intendedResult = booleanDeterminator.GetOrangeBoolean(currentDisplayLetter, streak, prevLetter); break;
            case "Yellow": intendedResult = booleanDeterminator.GetYellowBoolean(currentDisplayLetter, previousLetters, previousLettersSinceLastStrike); break;
            case "Green": intendedResult = booleanDeterminator.GetGreenBoolean(currentDisplayLetter); break;
            case "Jade": intendedResult = booleanDeterminator.GetJadeBoolean(currentDisplayLetter, streak, previousLetters); break;
            case "Cyan": intendedResult = booleanDeterminator.GetCyanBoolean(currentDisplayLetter); break;
            case "Blue": intendedResult = booleanDeterminator.GetBlueBoolean(currentDisplayLetter, streak, previousLetters, startMinutes); break;
            case "Violet": intendedResult = booleanDeterminator.GetVioletBoolean(currentDisplayLetter, startMinutes); break;
            case "Magenta": intendedResult = booleanDeterminator.GetMagentaBoolean(currentDisplayLetter, previousLetters); break;
            case "Rose": intendedResult = booleanDeterminator.GetRoseBoolean(currentDisplayLetter, prevLetter); break;
            default: throw new Exception("A non-color " + currentDisplayColor + " was attempted to be taken as input.");
        }
        Debug.LogFormat("[Letter Logic #{0}] For {3} (press count {4}), you pressed {1}. The output is {2}.", _moduleID, buttonBoolean, intendedResult, currentDisplayColor + " " + currentDisplayLetter, streak);

        if (isSubmissionMode)
        {
            previousLetters += currentDisplayLetter;
            streak++;
            currentPosition = (currentPosition + 1) % (finalManual.Length / 5);

            inputArray.Add(buttonBoolean);
            submissionArray.Add(intendedResult);

            string referredString = finalManual.Substring(currentPosition * 5, 5);
            currentDisplayColor = colorNames["roygjcbvms".IndexOf(referredString[1])];
            currentDisplayLetter = referredString[2];
        }
        else if (isLetterGray && buttonBoolean == intendedResult)
        {
            isInteractable = false;

            Debug.LogFormat("[Letter Logic #{0}] That is correct! Activating module...", _moduleID);
            previousLetters += currentDisplayLetter;
            streak++;
            currentPosition = (currentPosition + 1) % (finalManual.Length / 5);
            string referredString = finalManual.Substring(currentPosition * 5, 5);
            currentDisplayColor = colorNames["roygjcbvms".IndexOf(referredString[1])];
            currentDisplayLetter = referredString[2];
            activateModule = StartCoroutine(ActivateModule());
        }
        else if (buttonBoolean == intendedResult) // Correct (not gray), go to next letter
        {
            previousLetters += currentDisplayLetter;
            streak++;
            currentPosition = (currentPosition + 1) % (finalManual.Length / 5);

            bool willTurnGray = false;

            Debug.LogFormat("[Letter Logic #{0}] That is correct! Going to next letter...", _moduleID);

            // Determine if there is enough information that warrants a unique sequence of letters
            // Using <=1 instead of ==1 as a failsafe
            if (!isLetterGray && Regex.Matches(finalManual, previousColoredLetters.Replace("[", "\\["), RegexOptions.CultureInvariant).Count <= 1)
            {
                Debug.LogFormat("[Letter Logic #{0}] There is only one way to form the sequence of colored letters that accounts for non-letters.", _moduleID);
                if (Regex.Matches(Regex.Replace(finalManual, "[ /]", "", RegexOptions.CultureInvariant), previousColoredLetters.Replace("[", "\\["), RegexOptions.CultureInvariant).Count <= 1) {
                    Debug.LogFormat("[Letter Logic #{0}] There is also only one way to form the sequence of colored letters that doesn't account for non-letters.", _moduleID);
                    if (Regex.Matches(manualWithSpaces.Where(x => x != ' ').Join(""), previousLetters, RegexOptions.CultureInvariant).Count <= 6)
                    {
                        Debug.LogFormat("[Letter Logic #{0}] There are additionally at most six ways to form the sequence of noncolored letters that doesn't account for non-letters.", _moduleID);
                        if (Regex.Matches(manualWithSpaces, previousColoredLetters.Where(x => "ABCDEFGHIJKLMNOPQRSTUVWXYZ ".Contains(x)).Join(""), RegexOptions.CultureInvariant).Count <= 6)
                        {
                            Debug.LogFormat("[Letter Logic #{0}] There are finally at most six ways of finding the exact sequence of noncolored letters that does account for non-letters.", _moduleID);
                            if (previousLetters.Length < Rnd.Range(6, 9))
                            {
                                Debug.LogFormat("[Letter Logic #{0}] The letter would normally turn gray here, but there are not enough previous letters for that to happen. It will have to wait.", _moduleID);
                            }
                            else
                            {
                                Debug.LogFormat("[Letter Logic #{0}] This is enough information for the displayed letter to turn gray.", _moduleID);
                                willTurnGray = true;
                            }
                        }
                    }
                }
            }
            //willTurnGray = true; // This is just for testing

            string referredString = finalManual.Substring(currentPosition * 5, 5);
            nextDisplayColor = colorNames["roygjcbvms".IndexOf(referredString[1])];
            nextDisplayLetter = referredString[2];
            previousColoredLetters += referredString;

            Debug.LogFormat("[Letter Logic #{0}] The current set of previous letters is {1}, and the number of correct presses since the last strike on this module is {2}.", _moduleID, previousLetters, streak);
            Debug.LogFormat("[Letter Logic #{0}] The next letter, at index {3}, is a{4} {1} {2}. {5}", _moduleID, 
                nextDisplayColor, 
                nextDisplayLetter, 
                currentPosition, 
                nextDisplayColor[0] == 'O' ? "n" : "",
                willTurnGray ? "However, the module has displayed the letter in gray!" : "");
            if (!willTurnGray)
            {
                isSpaceNextOld = isSpaceNextNew;
                isSpaceNextNew = referredString.Last() == ' ';

                if (initializeDisplay != null)
                {
                    StopCoroutine(initializeDisplay);
                    initializeDisplay = null;
                }
                initializeDisplay = StartCoroutine(InitializeDisplay());
            }
            else
            {
                if (flashDisplay != null)
                {
                    StopCoroutine(flashDisplay);
                    flashDisplay = null;
                }
                grayDisplay = StartCoroutine(GrayDisplay());
            }
        }
        else
        {
            streak = 0;
            Debug.LogFormat("[Letter Logic #{0}] That is incorrect! Strike.", _moduleID);
            Module.HandleStrike();
        }
    }

    // Use this for initialization
    void Start () {
        colorblindText.text = "";
        colorblindText.gameObject.SetActive(colorblindMode.ColorblindModeActive);
        
        booleanDeterminator = GetComponent<BooleanDeterminator>();
        flashDisplay = StartCoroutine(FlashDisplay());
        manualWithSpaces = manualAsset.text;
        InitializeRuleseed();
        ColorizeManual();
    }

    void InitializeRuleseed()
    {
        int ruleseed = 0;
        // Determine Ruleseed
        Debug.LogFormat("[Letter Logic #{0}] Ruleseed {1} is being used as the initial ruleseed, which is {2} 100.", _moduleID, 
            RuleSeedable.GetRNG().Seed, RuleSeedable.GetRNG().Seed > 100 ? "greater than" : RuleSeedable.GetRNG().Seed == 100 ? "equal to" : "less than");
        Debug.LogFormat("[Letter Logic #{0}] The sum of the serial number digits is {1}. The bomb was activated on day {2} of this month. The sum of those values is {3}.", 
            _moduleID, Bomb.GetSerialNumberNumbers().Sum(), startDayOfMonth, Bomb.GetSerialNumberNumbers().Sum() + startDayOfMonth);
        if (RuleSeedable.GetRNG().Seed >= 100)
        {
            ruleseed = RuleSeedable.GetRNG().Seed - (Bomb.GetSerialNumberNumbers().Sum() + startDayOfMonth);
            Debug.LogFormat("[Letter Logic #{0}] Subtracting the obtained sum from the ruleseed yields the final ruleseed {1}.", _moduleID, ruleseed);
        }
        else
        {
            ruleseed = RuleSeedable.GetRNG().Seed + Bomb.GetSerialNumberNumbers().Sum() + startDayOfMonth;
            Debug.LogFormat("[Letter Logic #{0}] Adding the obtained sum to the ruleseed yields the final ruleseed {1}.", _moduleID, ruleseed);
        }

        RuleseedHandler rnd = new RuleseedHandler(ruleseed);


        colorNumArray = new List<int>();

        int arraySize = rnd.Next(8888, 13500);
		for (int i = 0; i < arraySize; i++)
        {
            colorNumArray.Add((rnd.Next(0, 10) + 3 * i) % 10);
        }
        for (int i = 0; i < arraySize; i++)
        {
            if (rnd.Next(0, 2) == rnd.Next(0, 2)) colorNumArray[i] = 9 - colorNumArray[i];
            colorNumArray[i] = (colorNumArray[i] + colorNumArray[rnd.Next(0, arraySize)]) % 10;
        }

        //Debug.LogFormat("[Letter Logic #{0}] {1}", _moduleID, colorNumArray.Select(x => colorNames[x]).Join(", "));
        //Debug.LogFormat("[Letter Logic #{0}] {1}", _moduleID, Enumerable.Range(5900, 59).Select(x => colorNames[colorNumArray[x]]).Join(", "));
    }

    void ColorizeManual()
    {
        finalManual = "";
        int j = 0;
        for (int i = 0; i < manualWithSpaces.Length - 1; i++)
        {
            finalManual += "[" + "roygjcbvms"[colorNumArray[j]] + manualWithSpaces[i] + "]";
            if (manualWithSpaces[i + 1] == ' ')
            {
                finalManual += " ";
                i++;
            }
            else
            {
                finalManual += "/";
            }
            j++;
        }
        //Debug.LogFormat("[Letter Logic #{0}] {1}", _moduleID, finalManual.Length);
    }

    void StartModule()
    {
        GameObject tpAPIGameObject = GameObject.Find("TwitchPlays_Info");
        if (tpAPIGameObject != null)
        {
            tpAPI = tpAPIGameObject.GetComponent<IDictionary<string, object>>();
            Debug.LogFormat("[Letter Logic #{0}] Twitch Plays is active.", _moduleID);
        }

        Audio.PlaySoundAtTransform("Startup", transform);
        currentPosition = Rnd.Range(0, finalManual.Length / 5 - 10); // To prevent confusion, avoid going over the length of the manual
        string referredString = finalManual.Substring(currentPosition * 5, 5);
        nextDisplayColor = colorNames["roygjcbvms".IndexOf(referredString[1])];
        nextDisplayLetter = referredString[2];
        isSpaceNextNew = referredString.Last() == ' ';
        previousColoredLetters += referredString;
        Debug.LogFormat("[Letter Logic #{0}] The first letter, at index {3}, is a{4} {1} {2}.", _moduleID, nextDisplayColor, nextDisplayLetter, currentPosition, nextDisplayColor[0] == 'O' ? "n" : "");

        if (initializeDisplay != null)
        {
            StopCoroutine(initializeDisplay);
            initializeDisplay = null;
        }
        initializeDisplay = StartCoroutine(InitializeDisplay());
    }
	
	// Update is called once per frame
	void Update () {
		
	}

    private IEnumerator InitializeDisplay()
    {
        colorblindText.text = "";
        isInteractable = false;
        if (currentDisplayLetter == ' ')
        {
            yield return new WaitForSeconds(0.5f);
        }
        else
        {
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    if ("7654".IndexOf(child.name.Last()) > i && segmentDisplays[currentDisplayLetter][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                    {
                        child.GetComponent<MeshRenderer>().material.color = colors[currentDisplayColor];
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                    }
                }
                yield return new WaitForSeconds(0.09f);
            }
        }
        currentDisplayColor = nextDisplayColor;
        currentDisplayLetter = nextDisplayLetter;
        if (isSpaceNextOld)
        {
            yield return new WaitForSeconds(0.22f);
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    fourteenSegmentDisplay.transform.GetChild(j).GetComponent<MeshRenderer>().material.color = new Color(1, 1, 1);
                }
                yield return new WaitForSeconds(0.02f);
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    fourteenSegmentDisplay.transform.GetChild(j).GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
                yield return new WaitForSeconds(0.02f);
            }
            yield return new WaitForSeconds(0.22f);
        }

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if ("7654".IndexOf(child.name.Last()) <= i && segmentDisplays[currentDisplayLetter][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = colors[currentDisplayColor];
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            yield return new WaitForSeconds(0.09f);
        }
        //Debug.LogFormat("[Letter Logic #{0}] Initialized.", _moduleID);
        isInteractable = true;
        colorblindText.text = currentDisplayColor.ToUpper();
        yield break;
    }

    private IEnumerator FlashDisplay()
    {
        yield return new WaitForSeconds(Rnd.Range(1f, 2f));
        while (true)
        {
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    Color tempColor = child.GetComponent<MeshRenderer>().material.color;
                    if ("4567".IndexOf(child.name.Last()) <= i)
                    {
                        child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material = segmentMaterials[0];
                    }
                    child.GetComponent<MeshRenderer>().material.color = tempColor;
                }
                yield return new WaitForSeconds(0.1f);
            }
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    Color tempColor = child.GetComponent<MeshRenderer>().material.color;
                    if ("4567".IndexOf(child.name.Last()) <= i)
                    {
                        child.GetComponent<MeshRenderer>().material = segmentMaterials[0];
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                    }
                    child.GetComponent<MeshRenderer>().material.color = tempColor;
                }
                yield return new WaitForSeconds(0.1f);
            }
            yield return new WaitForSeconds(0.707f);
        }
    }

    private IEnumerator GrayDisplay()
    {
        colorblindText.text = "";
        willStrikeOnInteraction = true;
        isLetterGray = true;
        if (tpAPI != null) tpAPI["ircConnectionSendMessage"] = "The displayed letter is now gray! The next command must have exactly 10 inputs!";

        int index = 0;
        string randomLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray().Shuffle().Take(13).Join("");

        for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
        {
            Transform child = fourteenSegmentDisplay.transform.GetChild(j);
            Color tempColor = child.GetComponent<MeshRenderer>().material.color;
            child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
            child.GetComponent<MeshRenderer>().material.color = tempColor;
        }

        elapsed = 0f;

        while (elapsed <= 0.25f)
        {
            index = (int)(elapsed * 13);
            Color randomColor = colors.PickRandom().Value;

            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (segmentDisplays[randomLetters[index]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            // Increase the time elapsed
            elapsed += Time.deltaTime;
            yield return null;
        }

        Audio.PlaySoundAtTransform("Gray", transform);

        while (elapsed <= 1f)
        {
            index = (int)(elapsed * 13);
            Color randomColor = colors.PickRandom().Value;

            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (segmentDisplays[randomLetters[index]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            // Increase the time elapsed
            elapsed += Time.deltaTime;
            yield return null;
        }

        currentDisplayColor = nextDisplayColor;
        currentDisplayLetter = nextDisplayLetter;

        elapsed -= 0.25f;
        float clipLength = 9.608f;
        colorblindText.text = "GRAY";

        while (elapsed <= clipLength)
        {
            float actualElapsed = elapsed - 0.75f;
            int strength = Mathf.Min(3, (int)(actualElapsed * 8f) - 1);
            int displayState = Mathf.Min((int)(actualElapsed / (3f / 11)), 31) % 2;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material = segmentMaterials[displayState];

                if ("4567".IndexOf(child.name.Last()) <= strength && segmentDisplays[nextDisplayLetter][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0.5f, 0.5f, 0.5f);
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            // Increase the time elapsed
            elapsed += Time.deltaTime;
            yield return null;
        }

        willStrikeOnInteraction = false;
    }

    private IEnumerator ActivateModule()
    {
        isInteractable = false;
        colorblindText.text = "";

        elapsed = 0f;

        elapseTime = StartCoroutine(ElapseTime());
        activationSound = Audio.PlaySoundAtTransformWithRef("Submission", transform);

        float targetTime = 0.08f;

        string randomNumbers = "0123456789".ToCharArray().Shuffle().Take(6).Join("");
        for (int i = 0; i < 6; i++)
        {
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (segmentDisplays[randomNumbers[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0.5f, 0.5f, 0.5f);
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            yield return new WaitUntil(() => elapsed > targetTime);

            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
            }

            yield return new WaitUntil(() => elapsed > targetTime + 0.045f);
            targetTime += 0.125f;
        }

        targetTime = 0.883f;
        string randomChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray().Shuffle().Take(26).Join("");
        yield return new WaitUntil(() => elapsed > targetTime);

        for (int i = 0; i < 6; i++)
        {
            Color randomColor = colors.PickRandom().Value;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                if (segmentDisplays[randomChars[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 0.125f;
            yield return new WaitUntil(() => elapsed > targetTime - 0.0625f);
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material = segmentMaterials[0];
                if (segmentDisplays[randomChars[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            yield return new WaitUntil(() => elapsed > targetTime);
        }
        for (int i = 6; i < 26; i++)
        {
            Color randomColor = colors.PickRandom().Value;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                if (segmentDisplays[randomChars[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 0.0625f;
            float shakeStrength = 0.003f;
            while (elapsed < targetTime)
            {
                yield return null;
                fullModule.transform.localPosition = new Vector3(Rnd.Range(-shakeStrength, shakeStrength), Rnd.Range(-shakeStrength, shakeStrength), Rnd.Range(-shakeStrength, shakeStrength));
            }
        }
        fullModule.transform.localPosition = new Vector3(0f, 0f, 0f);
        for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
        {
            Transform child = fourteenSegmentDisplay.transform.GetChild(j);
            child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
        }

        // 3.010, 3.199, 3.388
        // Difference 0.189
        targetTime = 3.010f;
        string[] validNums = {"7", "76", "765", "7654", "654", "54", "4", ""};
        yield return new WaitUntil(() => elapsed > targetTime);

        while (elapsed < 3.67f)
        {
            yield return null;
            int index = (int)Mathf.Min((elapsed - 3.010f) * 8 / 0.189f, 19) % 8;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (validNums[index].Contains(child.name.Last()) && segmentDisplays['9'][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(1, 1, 1);
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            if (index < 4) timer.GetComponent<MeshRenderer>().material.SetTextureOffset("_MainTex", new Vector2(0f, 0f));
            else timer.GetComponent<MeshRenderer>().material.SetTextureOffset("_MainTex", new Vector2(0f, -0.5f));
        }

        for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
        {
            Transform child = fourteenSegmentDisplay.transform.GetChild(j);

            Color tempColor = child.GetComponent<MeshRenderer>().material.color;
            child.GetComponent<MeshRenderer>().material = segmentMaterials[0];
            child.GetComponent<MeshRenderer>().material.color = tempColor;
        }

        // Start 3.890
        yield return new WaitUntil(() => 3.890f < elapsed);

        isInteractable = true;
        isSubmissionMode = true;

        string[] predictedLetters = new string[9];

        for (int i = 0; i < 9; i++)
        {
            string referredString = finalManual.Substring(((currentPosition + i) % (finalManual.Length / 5)) * 5, 5);
            string result = colorNames["roygjcbvms".IndexOf(referredString[1])];
            result += " " + referredString[2];

            predictedLetters[i] = result;
        }
        Debug.LogFormat("[Letter Logic #{0}] The next 9 letters are: {1}.", _moduleID, predictedLetters.Join(", "));

        // Start submission
        while (elapsed < 10.29f)
        {
            yield return null;
            int index = (int)((elapsed - 3.890f) * 8 / 0.2f) % 8;
            int numberDisplay = Math.Max(9 - inputArray.Count(), 0);
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (validNums[index].Contains(child.name.Last()))
                {
                    child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material = segmentMaterials[0];
                }
                if (segmentDisplays[("" + numberDisplay)[0]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(1, 1, 1);
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }

            float textureOffset = (elapsed - 3.890f) / 6.4f * -0.5f;
            timer.GetComponent<MeshRenderer>().material.SetTextureOffset("_MainTex", new Vector2(0f, textureOffset));
        }

        timer.GetComponent<MeshRenderer>().material.SetTextureOffset("_MainTex", new Vector2(0f, -0.5f));
        isInteractable = false;
        targetTime = 10.29f;

        // Part 1/4: Random characters, uniform color
        randomChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray().Shuffle().Take(32).Join("");
        
        for (int i = 0; i < 32; i++)
        {
            Color randomColor = colors.PickRandom().Value;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                child.GetComponent<MeshRenderer>().material = segmentMaterials[1];
                if (segmentDisplays[randomChars[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 15f / 428;
            yield return new WaitUntil(() => elapsed >= targetTime);
        }

        // Part 2/4: Random characters, random color
        randomChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray().Shuffle().Take(32).Join("");

        for (int i = 0; i < 32; i++)
        {
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (segmentDisplays[randomChars[i]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = colors.PickRandom().Value;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 15f / 428;
            yield return new WaitUntil(() => elapsed >= targetTime);
        }

        // Part 3/4: Gibberish, random color
        for (int i = 0; i < 32; i++)
        {
            randomChars = "00000000000001111111111111".ToCharArray().Shuffle().Take(14).Join("");
            Color randomColor = colors.PickRandom().Value;
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (randomChars[int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                {
                    child.GetComponent<MeshRenderer>().material.color = randomColor;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 15f / 428;
            yield return new WaitUntil(() => elapsed >= targetTime);
        }

        // Part 4/4: Gibberish, random color
        for (int i = 0; i < 32; i++)
        {
            for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
            {
                Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                if (Rnd.Range(0, 31) >= i)
                {
                    child.GetComponent<MeshRenderer>().material.color = colors.PickRandom().Value;
                }
                else
                {
                    child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                }
            }
            targetTime += 15f / 428;
            yield return new WaitUntil(() => elapsed >= targetTime);
        }

        // Check the answer
        bool willStrike = false;
        if (inputArray.Count() != 9)
        {
            Debug.LogFormat("[Letter Logic #{0}] There were {1} inputs instead of 9, which invalidates the submission.", _moduleID, inputArray.Count());
            willStrike = true;
        }
        else 
        {
            int[] invalidPositions = Enumerable.Range(0, 9).Where(x => inputArray[x] != submissionArray[x]).Select(x => x + 1).ToArray();
            if (invalidPositions.Length > 0)
            {
                Debug.LogFormat("[Letter Logic #{0}] The following inputs (1-indexed) are incorrect: {1}.", _moduleID, invalidPositions.Join(", "));
                willStrike = true;
            }
        }

        if (willStrike) // Incorrect answer, strike
        {
            activationSound.StopSound();
            Audio.PlaySoundAtTransform("Strike", transform);
            elapsed = 0f;

            // Target: 3.410
            while (elapsed < 3.410f)
            {
                float shakeStrength = elapsed / 1000;
                fullModule.transform.localPosition = new Vector3(Rnd.Range(-shakeStrength, shakeStrength), Rnd.Range(-shakeStrength, shakeStrength), Rnd.Range(-shakeStrength, shakeStrength));
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    if (Rnd.Range(0f, 3.410f) < elapsed)
                    {
                        child.GetComponent<MeshRenderer>().material.color = new Color(0.5f, 0.5f, 0.5f);
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                    }
                }
                yield return null;
            }
            fullModule.transform.localPosition = new Vector3(0f, 0f, 0f);
            falseButton.AddInteractionPunch(428f);

            Debug.LogFormat("[Letter Logic #{0}] The submission was incorrect! Strike. Regenerating module...", _moduleID);
            Module.HandleStrike();

            if (flashDisplay != null)
            {
                StopCoroutine(flashDisplay);
                flashDisplay = null;
            }
            flashDisplay = StartCoroutine(FlashDisplay());

            for (int i = 0; i < 8; i++)
            {
                int index = (int)Mathf.Min((elapsed - 3.010f) * 8 / 0.189f, 19) % 8;
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    if (validNums[i].Contains(child.name.Last()))
                    {
                        child.GetComponent<MeshRenderer>().material.color = colors["Red"];
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                    }
                }
                yield return new WaitForSeconds(0.125f);
            }

            yield return new WaitForSeconds(Rnd.Range(2f, 3f));

            if (elapseTime != null)
            {
                StopCoroutine(elapseTime);
                elapseTime = null;
            }

            // Regenerate the module
            streak = 0; 
            previousColoredLetters = "";
            previousLetters = "";
            currentDisplayLetter = ' ';
            isLetterGray = false;
            isSubmissionMode = false;
            isSpaceNextOld = false;
            inputArray.Clear();
            submissionArray.Clear();

            currentPosition = Rnd.Range(0, finalManual.Length / 5 - 10);
            string referredString = finalManual.Substring(currentPosition * 5, 5);
            nextDisplayColor = colorNames["roygjcbvms".IndexOf(referredString[1])];
            nextDisplayLetter = referredString[2];
            isSpaceNextNew = referredString.Last() == ' ';
            previousColoredLetters += referredString;
            Debug.LogFormat("[Letter Logic #{0}] The first letter, at index {3}, is a{4} {1} {2}.", _moduleID, nextDisplayColor, nextDisplayLetter, currentPosition, nextDisplayColor[0] == 'O' ? "n" : "");

            if (initializeDisplay != null)
            {
                StopCoroutine(initializeDisplay);
                initializeDisplay = null;
            }
            initializeDisplay = StartCoroutine(InitializeDisplay());
        }
        else // Solve the module
        {
            string[] solveMessages =
            {
                "rMrArDrEsBsYbBcCmMgGyFy1y1y3y7",
                "jSjOjNjGvMvAvXm4m2m8oOoMoEoGoA",
                "gLgEgTgTgEgRcLcOcGcIcCbDbObNbE",
                "sYsAsYmMmOmDmUmLmEvSvOvLvVvEvD"
            };

            targetTime = 13.658f;
            validNums = new string[]{ "4", "45", "456", "4567", "567", "67", "7", ""};
            string solveMessage = solveMessages.PickRandom();
            yield return new WaitUntil(() => elapsed > targetTime);

            if (flashDisplay != null)
            {
                StopCoroutine(flashDisplay);
                flashDisplay = null;
            }
            flashDisplay = StartCoroutine(FlashDisplay());

            for (int i = 0; i < 15; i++)
            {
                targetTime += 60f / 140;
                string solveColor = colorNames["roygjcbvms".IndexOf(solveMessage[i * 2])];

                while (elapsed < targetTime)
                {
                    int index = (int)((elapsed - targetTime + 60f / 140) * 8 / (60f / 140));
                    for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                    {
                        Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                        if (validNums[index].Contains(child.name.Last()) && segmentDisplays[solveMessage[i * 2 + 1]][int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                        {
                            child.GetComponent<MeshRenderer>().material.color = colors[solveColor];
                        }
                        else
                        {
                            child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                        }
                    }
                    yield return null;
                }
            }

            Debug.LogFormat("[Letter Logic #{0}] Module solved!", _moduleID);
            Module.HandlePass();
            targetTime += 30f / 140;

            while (elapsed < targetTime)
            {
                int index = (int)((elapsed - targetTime + 60f / 140) * 8 / (60f / 140)) - 4;
                for (int j = 0; j < fourteenSegmentDisplay.transform.childCount; j++)
                {
                    Transform child = fourteenSegmentDisplay.transform.GetChild(j);
                    if (validNums[index].Contains(child.name.Last()) && "00001000110000"[int.Parse(child.name.Substring(7, 2)) - 1] == '1')
                    {
                        child.GetComponent<MeshRenderer>().material.color = colors["Green"];
                    }
                    else
                    {
                        child.GetComponent<MeshRenderer>().material.color = new Color(0, 0, 0);
                    }
                }
                yield return null;
            }

            yield return new WaitUntil(() => elapsed > 21.595f);
            activationSound.StopSound();
            if (elapseTime != null)
            {
                StopCoroutine(elapseTime);
                elapseTime = null;
            }
        }
    }

    private IEnumerator ElapseTime()
    {
        while (true)
        {
            yield return null;
            elapsed += Time.deltaTime;
        }
    }

    // Twitch Plays

#pragma warning disable 414
    private string TwitchHelpMessage = @"!{0} true // !{0} false [Press the true or false button. Cannot be chained until the letter is gray.]
!{0} false false false false false false false false false false [Use exactly 10 buttons when the letter IS gray. This will solve the module.]
!{0} read [Get the display's color and letter. Useful for colorblindness.]";
#pragma warning restore 414

    public IEnumerator ProcessTwitchCommand(string command)
    {
        yield return null;
        command = command.ToLowerInvariant();

        if (command == "read") // Read command
        {
            if (isLetterGray) yield return string.Format("sendtochat The module is displaying a Gray {0}!", currentDisplayLetter);
            else yield return string.Format("sendtochat The module is displaying a{0} {1} {2}!", currentDisplayColor[0] == 'O' ? "n" : "", currentDisplayColor, currentDisplayLetter);
        }
        else if (!isInteractable || willStrikeOnInteraction)
        {
            yield return "sendtochaterror You cannot interact with the module at this time!";
        }
        else if (command == "true" || command == "false") // Press a true or false button once
        {
            if (!isLetterGray) PressButton(command == "true");
            else yield return "sendtochaterror You need 10 inputs for the gray letter!";
        }
        else
        {
            string[] parameters = command.Split(' ');
            if (parameters.Length == 10)
            {
                if (parameters.Any(x => !"true,false".Split(',').Contains(x)))
                {
                    yield return string.Format("sendtochaterror The string {0} doesn't exist!", parameters.First(x => !"true,false".Split(',').Contains(x)));
                }
                else if (!isLetterGray)
                {
                    yield return "sendtochaterror You cannot send a set of 10 inputs in one command yet!";
                }
                else if (inputArray.Count() == 9)
                {
                    yield return "sendtochaterror You have already made a set of 10 inputs!";
                }
                else
                {
                    bool[] tpInputs = parameters.Select(x => x == "true").ToArray();
                    PressButton(tpInputs[0]);
                    yield return new WaitForSeconds(0.2f);
                    if (streak == 0) yield break; // Stop command if the module strikes. Does not run if the module *didn't* strike beccause otherwise streak would've been at least 1.
                    yield return new WaitUntil(() => isInteractable);
                    for (int i = 1; i < 10; i++)
                    {
                        PressButton(tpInputs[i]);
                        yield return new WaitForSeconds(0.2f);
                    }
                    yield return "solve";
                    yield return "strike";
                }
            }
            else yield return "sendtochaterror That command doesn't exist!";
        }
    }

    // Ruleseed handling
    private class RuleseedHandler
    {
        public int seed;
        public int _inext;
        public int _inextp;
        public int[] _seedArray = Enumerable.Range(0, 56).Select(x => 0).ToArray();

        public RuleseedHandler(int seed)
        {
            this.seed = seed;
            int num = 161803398 - Math.Abs(seed);
            _seedArray[55] = num;
            int num2 = 1;
            for (int i = 1; i < 55; i++)
            {
                int num3 = 21 * i % 55;
                _seedArray[num3] = num2;
                num2 = num - num2;
                if (num2 < 0) num2 += int.MaxValue;
                num = _seedArray[num3];
            }
            for (int j = 1; j < 5; j++)
            {
                for (int k = 1; k < 56; k++)
                {
                    _seedArray[k] -= _seedArray[1 + (k + 30) % 55];
                    if (_seedArray[k] < 0) _seedArray[k] += int.MaxValue;
                }
            }
            _inext = 0;
            _inextp = 31;
        }

        public int Next(int minValue, int maxValue)
        {
            uint num = (uint)(maxValue - minValue);
            if (num <= 1u) return minValue;
            else return (int)((uint)(Sample() * num) + (ulong)minValue);
        }

        private double Sample()
        {
            if (++_inext >= 56) _inext = 1;
            if (++_inextp >= 56) _inextp = 1;
            int num = _seedArray[_inext] - _seedArray[_inextp];
            if (num < 0) num += int.MaxValue;
            _seedArray[_inext] = num;
            return num * 4.6566128752457969e-10;
        }
    }
}
