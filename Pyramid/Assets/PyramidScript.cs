using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

public class PyramidScript : MonoBehaviour {

    // Module ID
    static int _moduleIDCounter = 1;
    int _moduleID;

    // Public stuff
    public KMAudio Audio;
    public KMBombInfo Bomb;
    public KMBombModule Module;
    public Transform Pyramid;
    public GameObject _vertexPrefab;
    public GameObject _edgePrefab;
    public GameObject _highlightPrefab;
    public GameObject _textPrefab;
    public GameObject Faces;

    // Calculations
    private double height; // What is the height of the pyramid?
    private int[] bases; // What are the bases of the pyramid?
    private string[] displayedNumbers; // What are the displayed numbers (i.e. height encrypted into bases)?
    private string answer;
    private string submission = "";
    private int vertex0Index;

    void Awake()
    {
        _moduleID = _moduleIDCounter++;
    }

    // Use this for initialization
    void Start () {
        // Generate the integers
        int vertexCount = Rnd.Range(6, 10);

        int iterationCount = 1;
        int[] possibleBases = Enumerable.Range(5, 12).Where(x => x != 10).ToArray();

        int[] cubeVolumes = new int[vertexCount];

        while (iterationCount <= 1000)
        {
            if (iterationCount < 1000)
            {
                possibleBases.Shuffle();
                bases = new int[] { 10 }.Union(possibleBases.Take(vertexCount - 1)).ToArray().Shuffle();
            }
            else
            {
                vertexCount = 4;
                bases = new int[] { 7, 8, 9, 10 };
                cubeVolumes = bases.Select((x, i) => x + bases[(i + 1) % vertexCount]).ToArray();
                break;
            }

            cubeVolumes = bases.Select((x, i) => x + bases[(i + 1) % vertexCount]).ToArray();
            
            if (cubeVolumes.Count(x => x == 27) == 1) // Is there exactly one cube with a side length of 3?
            {
                break;
            }
            else if (cubeVolumes.Any(x => cubeVolumes.Count(y => y == x) == 1)) // Is there any cube size that is not tied with any other?
            {
                break;
            }
            else
            {
                iterationCount++;
            }
        }

        height = Math.Round(Rnd.Range(1e5f, 1e6f)) / 1000.0;

        Debug.LogFormat("[Pyramid #{0}] A pyramid has been generated after {1} attempt(s).", _moduleID, iterationCount);
        Debug.LogFormat("[Pyramid #{0}] The generated pyramid has {1} vertices.", _moduleID, vertexCount);
        Debug.LogFormat("[Pyramid #{0}] The height of the pyramid is {1}.", _moduleID, height);

        displayedNumbers = bases.Select(x => BaseEncrypt(height, x, 4)).ToArray();

        Debug.LogFormat("[Pyramid #{0}] The displayed numbers are {1}.", _moduleID, displayedNumbers.Join(", "));
        Debug.LogFormat("[Pyramid #{0}] The bases (cyclic) are {1}.", _moduleID, bases.Join(", "));
        Debug.LogFormat("[Pyramid #{0}] The volumes of the cubes are {1}.", _moduleID, cubeVolumes.Join(", "));
        Debug.LogFormat("[Pyramid #{0}] The side lengths of the cubes are {1}.", _moduleID, cubeVolumes.Select(x => Math.Pow(x, 1.0 / 3)).Join(", "));

        // Determine vertex 0. The one cube of side length 3, or otherwise the smallest cube not tied with any other.
        int zeroValue = cubeVolumes.Count(x => x == 27) == 1 ? 27 : cubeVolumes.Where(x => cubeVolumes.Count(y => y == x) == 1).Min(); // Smallest
        vertex0Index = Array.IndexOf(cubeVolumes, zeroValue);
        Debug.LogFormat("[Pyramid #{0}] Vertex 0 is the vertex associated with the cube of volume {1}.", _moduleID, zeroValue);

        for (int i = 0; i < bases.Length; i++)
        {
            int modifiedIndex = (i + vertex0Index + 1) % bases.Length;
            Debug.LogFormat("[Pyramid #{0}] Vertex {1} should have labels {2} and {3}, associated with volume {4}.",
                _moduleID,
                i,
                displayedNumbers[(modifiedIndex + bases.Length - 1) % bases.Length],
                displayedNumbers[modifiedIndex],
                bases[modifiedIndex] + bases[(modifiedIndex + bases.Length - 1) % bases.Length]
            );
        }

        double radius = cubeVolumes.Select(x => Math.Pow(x, 1.0 / 3)).Sum();
        Debug.LogFormat("[Pyramid #{0}] The radius of the polygonal base is {1}.", _moduleID, radius);

        int parSerCount = Bomb.GetPortCount(Port.Parallel) + Bomb.GetPortCount(Port.Serial);
        double area = 0;
        if (parSerCount % 2 == 1) // Sum of par/ser ports is ODD
        {
            Debug.LogFormat("[Pyramid #{0}] There are {1} par/ser ports, which is ODD. Therefore, we have the CIRCUMRADIUS.", _moduleID, parSerCount);
            Debug.LogFormat("[Pyramid #{0}] r = {1}, s = {2} -> 1/2 * {1}^2 * {2} * sin(360 / {2})", _moduleID, radius, vertexCount);

            area = 0.5 * radius * radius * vertexCount * Math.Sin(360d / vertexCount * Math.PI / 180);

            Debug.LogFormat("[Pyramid #{0}] The area of the polygonal base is {1}.", _moduleID, area);
        }
        else // Sum of par/ser ports is EVEN
        {
            Debug.LogFormat("[Pyramid #{0}] There are {1} par/ser ports, which is EVEN. Therefore, we have the INRADIUS.", _moduleID, parSerCount);
            Debug.LogFormat("[Pyramid #{0}] r = {1}, s = {2} -> {1}^2 * {2} * tan(180 / {2})", _moduleID, radius, vertexCount);

            area = radius * radius * vertexCount * Math.Tan(180d / vertexCount * Math.PI / 180);

            Debug.LogFormat("[Pyramid #{0}] The area of the polygonal base is {1}.", _moduleID, area);
        }

        Debug.LogFormat("[Pyramid #{0}] A = {1}, h = {2} -> 1 / 3 * {1} * {2}", _moduleID, area, height);

        double volume = 1.0 / 3 * area * height;

        Debug.LogFormat("[Pyramid #{0}] The volume of the pyramid is {1}.", _moduleID, volume);

        answer = BaseEncrypt(volume, vertexCount, Bomb.GetSerialNumberNumbers().Count());

        Debug.LogFormat("[Pyramid #{0}] You need to submit {1}.", _moduleID, answer);

        // Methods
        SpawnPyramid();
        SetupRotations();
    }

    private void SpawnPyramid()
    {
        float visualCircumradius = Rnd.Range(40f, 50f);
        GameObject sphere;
        GameObject highlight;
        GameObject cylinder;
        GameObject text;
        List<KMSelectable> selectables = new List<KMSelectable>();
        List<Vector3> vertices = new Vector3[bases.Length].ToList();
        Vector3 offset = new Vector3(0, -10, 0);

        // ===Polygonal Base===
        for (int i = 0; i < bases.Length; i++)
        {
            // Spheres
            sphere = Instantiate(_vertexPrefab, Pyramid);
            sphere.name = "Vertex " + i;
            sphere.transform.localPosition = new Vector3(
                Mathf.Sin(Mathf.PI * 2 * i / bases.Length),
                0f,
                Mathf.Cos(Mathf.PI * 2 * i / bases.Length)
            ) * visualCircumradius + offset;
            vertices[i] = sphere.transform.localPosition;

            // Highlights
            highlight = Instantiate(_highlightPrefab, sphere.transform);
            sphere.GetComponent<KMSelectable>().Parent = GetComponent<KMSelectable>();
            sphere.GetComponent<KMSelectable>().SelectableColliders = new[] { sphere.GetComponent<SphereCollider>() };
            sphere.GetComponent<KMSelectable>().Highlight = highlight.GetComponent<KMHighlightable>();
            selectables.Add(sphere.GetComponent<KMSelectable>());

            int i2 = i;
            sphere.GetComponent<KMSelectable>().OnInteract += () => PressVertex(i2);

            // Cylinders
            cylinder = Instantiate(_edgePrefab, Pyramid);
            cylinder.transform.localPosition = new Vector3(
                Mathf.Sin(Mathf.PI * 2 * (i + 0.5f) / bases.Length),
                0f,
                Mathf.Cos(Mathf.PI * 2 * (i + 0.5f) / bases.Length)
            ) * visualCircumradius * Mathf.Cos(180f / bases.Length * Mathf.PI / 180) + offset;
            cylinder.transform.localEulerAngles = new Vector3(-90f, 90f, (i + 0.5f) * 360f / bases.Length);
            cylinder.transform.localScale = new Vector3(3f,
                visualCircumradius * Mathf.Sin(180f / bases.Length * Mathf.PI / 180),
            3f);
        }

        // ===Tip===
        // Sphere
        sphere = Instantiate(_vertexPrefab, Pyramid);
        sphere.name = "Vertex TIP";
        float visualHeight = visualCircumradius * Rnd.Range(1.35f, 1.7f);
        sphere.transform.localPosition = new Vector3(0f, visualHeight, 0f) + offset;
        vertices.Add(sphere.transform.localPosition);

        // Highlight
        highlight = Instantiate(_highlightPrefab, sphere.transform);
        sphere.GetComponent<KMSelectable>().Parent = GetComponent<KMSelectable>();
        sphere.GetComponent<KMSelectable>().SelectableColliders = new[] { sphere.GetComponent<SphereCollider>() };
        sphere.GetComponent<KMSelectable>().Highlight = highlight.GetComponent<KMHighlightable>();
        selectables.Add(sphere.GetComponent<KMSelectable>());

        sphere.GetComponent<KMSelectable>().OnInteract += () => PressTip();

        // Cylinders
        for (int i = 0; i < bases.Length; i++)
        {
            cylinder = Instantiate(_edgePrefab, Pyramid);
            cylinder.transform.localPosition = new Vector3(
                Mathf.Sin(Mathf.PI * 2 * i / bases.Length) * visualCircumradius,
                visualHeight,
                Mathf.Cos(Mathf.PI * 2 * i / bases.Length) * visualCircumradius
            ) / 2f + offset;

            // Z can stay 0, X is tilt, Y is the rotation to make the cylinder face the center
            cylinder.transform.localEulerAngles = new Vector3(
                -Mathf.Atan(visualCircumradius / visualHeight) * 180f / Mathf.PI,
                i * 360f / bases.Length,
                0f
            );

            cylinder.transform.localScale = new Vector3(3f,
                Mathf.Pow(Mathf.Pow(visualCircumradius, 2) + Mathf.Pow(visualHeight, 2), 0.5f) / 2f,
            3f);
        }

        // ===Text===
        for (int i = 0; i < bases.Length; i++)
        {
            text = Instantiate(_textPrefab, Pyramid);

            Vector3 v1 = new Vector3(
                Mathf.Sin(Mathf.PI * 2 * (i + 0.5f) / bases.Length) * visualCircumradius,
                visualHeight,
                Mathf.Cos(Mathf.PI * 2 * (i + 0.5f) / bases.Length) * visualCircumradius
            ) / 2f;
            Vector3 v2 = new Vector3(
                Mathf.Sin(Mathf.PI * 2 * (i + 0.5f) / bases.Length),
                0f,
                Mathf.Cos(Mathf.PI * 2 * (i + 0.5f) / bases.Length)
            ) * visualCircumradius * Mathf.Cos(180f / bases.Length * Mathf.PI / 180);

            text.transform.localPosition = 0.1f * v1 + 0.9f * v2 + offset;

            text.transform.localEulerAngles = new Vector3(
                180f - Mathf.Atan(visualCircumradius * Mathf.Cos(180f / bases.Length * Mathf.PI / 180) / visualHeight) * 180f / Mathf.PI,
                (i + 0.5f) * 360f / bases.Length,
                -90f
            );
        }
        
        // ===Faces===
        List<int> triangles = new List<int>();
        Mesh face = new Mesh();
        Faces.GetComponent<MeshFilter>().mesh = face;
        face.Clear();
        face.vertices = vertices.ToArray();

        for (int i = 0; i < bases.Length - 2; i++)
        {
            triangles.AddRange(new List<int> {
                0, i + 1, i + 2
            });
        }

        for (int i = 0; i < bases.Length; i++)
        {
            triangles.AddRange(new List<int> {
                bases.Length, i, (i + 1) % bases.Length
            });
        }

        face.triangles = triangles.ToArray();
        face.RecalculateNormals();

        // ===Update Children===
        GetComponent<KMSelectable>().Children = selectables.ToArray();
        GetComponent<KMSelectable>().UpdateChildrenProperly();

        // ===Colors===
        float hue = Rnd.Range(0f, 1f);
        float sat = Rnd.Range(.6f, .9f);
        float val = Rnd.Range(.75f, 1f);

        for (int i = 0; i < Pyramid.childCount; i++)
        {
            Transform t = Pyramid.transform.GetChild(i);
            if (t.name.Contains("Text"))
            {
                t.GetComponent<TextMesh>().color = Color.HSVToRGB(hue, sat, val);
            }
            else
            {
                Color moduleColor = Color.HSVToRGB(hue, sat, val);
                if (t.name.Contains("Faces"))
                {
                    moduleColor = Color.HSVToRGB(hue, sat * .8f, val * .75f);
                    moduleColor.a = .2f;
                }
                else if (!t.name.Contains("Cylinder"))
                {
                    moduleColor = Color.HSVToRGB(hue, sat * .8f, val * .75f);
                }

                t.GetComponent<MeshRenderer>().material.color = moduleColor;
            }
        }

        // ===Text Labels===
        int index = 0;
        for (int i = 0; i < Pyramid.childCount; i++)
        {
            Transform t = Pyramid.transform.GetChild(i);
            if (t.name.Contains("Text("))
            {
                int modifiedIndex = (index + vertex0Index + 1) % bases.Length;
                t.GetComponent<TextMesh>().text = displayedNumbers[modifiedIndex];
                index++;
            }
        }
    }

    /// <summary>
    /// Convert a number from decimal to a different base.
    /// </summary>
    /// <param name="num">The number that needs to be encrypted.</param>
    /// <param name="baseUsed">The base to be converted to.</param>
    /// <param name="precision">How many decimal places to use.</param>
    /// <returns></returns>
    private string BaseEncrypt(double num, int baseUsed, int precision)
    {
        string _ALPHABET = "0123456789ABCDEF";
        string result = "";
        int integerPart = (int)num;

        // Step 1: Encrypt the integer part
        while (integerPart > 0)
        {
            result = _ALPHABET[integerPart % baseUsed] + result;
            integerPart /= baseUsed;
        }

        int integerLength = result.Length;
        List<int> values = result.Select(x => _ALPHABET.IndexOf(x)).ToList();

        //if (baseUsed == 10) Debug.LogFormat("[Pyramid #{0}] The integer part is {1}.", _moduleID, result);
        //Debug.LogFormat("[Pyramid #{0}] Result is {1}.", _moduleID, result);

        // Step 2a: Encrypt the fractional part, to the given precision
        double fractionPart = num % 1;
        //if (baseUsed == 10) Debug.LogFormat("[Pyramid #{0}] fractionPart = {1}.", _moduleID, fractionPart);
        for (int i = 0; i < precision; i++)
        {
            fractionPart *= baseUsed;
            values.Add((int)fractionPart);
            //if (baseUsed == 10) Debug.LogFormat("[Pyramid #{0}] fractionPart = {1}, added {2}.", _moduleID, fractionPart, (int)fractionPart);
            fractionPart %= 1;
        }

        // Step 2b: Round accordingly
        if (fractionPart >= 0.5)
        {
            values[values.Count - 1]++; // Increase the last value by 1

            if (values.Any(x => x == baseUsed))
            {
                /*
                 * Go through each number in values and determine where the illegal value is
                 */
                for (int i = values.Count - 1; i >= 0; i--)
                {
                    if (values[i] >= baseUsed)
                    {
                        values[i] -= baseUsed;
                        if (i == 0) // If, by rounding, we turn the number from 999.99 into 000.00 or something like that, prepend a 1.
                        {
                            values.Insert(0, 1);
                        }
                        else
                        {
                            values[i - 1]++;
                        }
                    }
                }
            }
        }

        //if (baseUsed == 10) Debug.LogFormat("[Pyramid #{0}] Values is {1}.", _moduleID, values.Join(", "));

        result = values.Select(x => _ALPHABET[x]).Join("");
        result = result.Substring(0, integerLength) + "." + result.Substring(integerLength);

        // BaseEncrypt complete
        return result;
    }

    private bool PressVertex(int x)
    {
        if (submission == "!") // Prevent anything special from happening when the module is solved.
        {
            Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
            GetComponent<KMSelectable>().AddInteractionPunch(0.1f);
            return false;
        }

        submission += "" + x;
        Debug.LogFormat("[Pyramid #{0}] You pressed vertex {1}. Your current input is {2}.", _moduleID, x, submission);
        Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
        GetComponent<KMSelectable>().AddInteractionPunch(0.1f);
        return false;
    }

    private bool PressTip()
    {
        if (submission == "!") // Prevent anything special from happening when the module is solved.
        {
            Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
            GetComponent<KMSelectable>().AddInteractionPunch(0.1f);
            return false;
        }

        if (!submission.Contains('.')) // If there is no period in the submission, press the tip to add one.
        {
            submission += ".";
            Debug.LogFormat("[Pyramid #{0}] You pressed the tip. Your current input is {1}.", _moduleID, submission);
            Audio.PlaySoundAtTransform("Bleep" + (Rnd.Range(0, 2) * 6 + 3), transform);
        }
        else if (submission == answer) // Correct answer -- module solved!
        {
            Debug.LogFormat("[Pyramid #{0}] You pressed the tip and submitted {1}. Correct! Module solved!", _moduleID, submission);
            submission = "!";
            Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.CorrectChime, transform);
            Module.HandlePass();
            StartCoroutine(SolveAnim());
        }
        else
        {
            Debug.LogFormat("[Pyramid #{0}] You pressed the tip and submitted {1}, but the answer was {2}. Incorrect!", _moduleID, submission, answer);
            submission = "";
            Module.HandleStrike();
        }
        Audio.PlayGameSoundAtTransform(KMSoundOverride.SoundEffect.ButtonPress, transform);
        GetComponent<KMSelectable>().AddInteractionPunch(0.1f);
        return false;
    }

    // Solve animation
    private IEnumerator SolveAnim()
    {
        solveTime = elapsed;

        float hue = 0.5f;
        float sat = 0f;
        float val = 0.5f;

        for (int i = 0; i < Pyramid.childCount; i++)
        {
            Transform t = Pyramid.transform.GetChild(i);
            if (t.name.Contains("Text"))
            {
                t.GetComponent<TextMesh>().color = Color.HSVToRGB(hue, sat, val);
            }
            else
            {
                Color moduleColor = Color.HSVToRGB(hue, sat, val);
                if (t.name.Contains("Faces"))
                {
                    moduleColor = Color.HSVToRGB(hue, sat * .8f, val * .75f);
                    moduleColor.a = .2f;
                }
                else if (!t.name.Contains("Cylinder"))
                {
                    moduleColor = Color.HSVToRGB(hue, sat * .8f, val * .75f);
                }

                t.GetComponent<MeshRenderer>().material.color = moduleColor;
            }
        }
        
        for (int i = 0; i < Pyramid.childCount; i++)
        {
            Transform t = Pyramid.transform.GetChild(i);
            if (t.name.Contains("Text("))
            {
                int j = t.GetComponent<TextMesh>().text.Length;
                while (t.GetComponent<TextMesh>().text != "")
                {
                    j--;
                    t.GetComponent<TextMesh>().text = t.GetComponent<TextMesh>().text.Substring(0, j);
                    yield return new WaitForSeconds(0.04f);
                }
            }
        }

        int index = 0;

        string[][] solveMessages = new string[]
        {
            // 6 words
            "Created by BCMGF1137 Made for ItsDash16",
            "Did you enjoy this module? :)",
            "*insert some groovy solve message here*",
            "Thanks VFlyer for being a playtester!",

            // 7 words
            "Pyramid made by BCMGF1137 made for ItsDash16",
            "Thanks for playing Pyramid, I appreciate it!",
            "You solved Pyramid, I'm impressed... Nicely done.",

            // 8 words
            "Could have been executed better but oh well.",
            "Special thanks to UnrulyJuli3 and Frog The Toast",
            "Pyramid created by BCMGF1137 for Secret Santa 3",

            // 9 words
            "Yes, I wanted this to look similar to Hypercube.",
            "Yo? A 9-vertex Pyramid solve? You actually did it??",
            "Have you tried the other Secret Santa mods yet?",
            "You now know how to calculate a pyramid's volume.",
        }.Select(x => x.Split(' ').Reverse().ToArray()).ToArray();

        string[] selectedText = solveMessages.Where(x => x.Length == bases.Length).PickRandom();

        for (int i = Pyramid.childCount - 1; i >= 0; i--)
        {
            Transform t = Pyramid.transform.GetChild(i);
            if (t.name.Contains("Text("))
            {
                int j = 0;
                while (t.GetComponent<TextMesh>().text != selectedText[index])
                {
                    j++;
                    t.GetComponent<TextMesh>().text = selectedText[index].Substring(0, j);
                    yield return new WaitForSeconds(0.04f);
                }
                index++;
            }
        }
    }

    // Rotating the pyramid.
    /* 
     * Normally, I don't like putting these variables in the middle of my code. 
     * However, I did it anyway to make it easier for me to code the rotations.
     */
    private float sineSpeed;
    private float cosineSpeed;
    private float rotationSpeed1 = 0f;
    private float rotationSpeed2 = 0f;

    private float elapsed = 0f;
    private float actualElapsed = 0f;
    private float solveTime = 0f;

    private void SetupRotations() // Already called in Start()
    {
        sineSpeed = Rnd.Range(0.010f, 0.011f) * Rnd.Range(0, 2) == 0 ? -1 : 1;
        cosineSpeed = Rnd.Range(0.010f, 0.011f) * Rnd.Range(0, 2) == 0 ? -1 : 1;
        rotationSpeed1 = Rnd.Range(0.010f, 0.011f) * Rnd.Range(0, 2) == 0 ? -1 : 1;
        rotationSpeed2 = Rnd.Range(0.010f, 0.011f) * Rnd.Range(0, 2) == 0 ? -1 : 1;
        elapsed = Rnd.Range(0f, 1e5f);
    }

    // Update is called once per frame
    void Update()
    {
        float divider = Mathf.Pow(10f, Mathf.Max(0, Mathf.Min(20, submission != "!" ? 0 : (actualElapsed - solveTime))));
        elapsed += Time.deltaTime / divider;
        if (submission == "!") actualElapsed += Time.deltaTime;
        else actualElapsed = elapsed;

        Pyramid.localEulerAngles = new Vector3(
            Mathf.Sin(elapsed * sineSpeed / 3f) * 18,
            Mathf.Sin(elapsed * rotationSpeed1 / 30f) * 573,
            Mathf.Cos(elapsed * cosineSpeed / 3f) * 18
        );
        Pyramid.parent.localEulerAngles = new Vector3(
            0,
            Mathf.Sin(elapsed * rotationSpeed2 / 30f) * 428,
            0
        );

        // Old implementation that was annoying to read/submit
        /*
        Pyramid.localEulerAngles = new Vector3(
            Mathf.Sin(elapsed * rotationMultipliers[0] + rotationOffsets[0]) * 1080f,
            Mathf.Sin(elapsed * rotationMultipliers[1] + rotationOffsets[1]) * 1080f,
            Mathf.Sin(elapsed * rotationMultipliers[2] + rotationOffsets[2]) * 1080f
        );
        */
    }

    // Twitch Plays handling
#pragma warning disable 414
    private readonly string TwitchHelpMessage = "!{0} 1234.56 [Submit 1234.56 into the module. There must be at least one decimal point, and digits cannot exceed the highest index of any vertex.]" +
        "\n!{0} tilt175 25 [Enhance viewing the numbers on the pyramid by tilting the module. This is a built-in command for all of Twitch Plays.]";
#pragma warning restore 414

    private IEnumerator ProcessTwitchCommand(string command)
    {
        yield return null;
        if (Regex.IsMatch(command, "^\\d+\\.\\d+$", RegexOptions.CultureInvariant))
        {
            if (command.Any(x => "0123456789".IndexOf(x) >= bases.Length))
            {
                yield return "sendtochaterror Vertex " + command.First(x => "0123456789".IndexOf(x) >= bases.Length) + " doesn't exist!";
                yield return "unsubmittablepenalty";
            }
            else
            {
                for (int i = 0; i < command.Length; i++)
                {
                    char c = command[i];
                    if (c == '.') PressTip();
                    else PressVertex("0123456789".IndexOf(c));
                    yield return new WaitForSeconds(0.1f);
                }
                PressTip();
            }
        }
        else if (Regex.IsMatch(command, "^\\d+$", RegexOptions.CultureInvariant))
        {
            yield return "sendtochaterror You are supposed to submit a number with a decimal point!";
        }
        else
        {
            yield return "sendtochaterror You are supposed to submit a number!";
        }
    }
}
