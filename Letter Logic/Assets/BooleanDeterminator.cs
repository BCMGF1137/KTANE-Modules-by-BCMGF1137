using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;

public class BooleanDeterminator : MonoBehaviour {
    public KMBombInfo Bomb;
    private string startDayOfWeek = DateTime.Now.DayOfWeek.ToString();
    private int startDayOfMonth = DateTime.Now.Day;
    private readonly string _BASE36ALPHABET = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    public bool GetRedBoolean(char letter)
    {
        switch (letter)
        {
            case 'A': return Bomb.GetBatteryCount() == Bomb.GetIndicators().Count();
            case 'B': return Bomb.GetSerialNumberLetters().Count() > Bomb.GetSerialNumberNumbers().Count();
            case 'C': return Bomb.IsIndicatorPresent("IND");
            case 'D': return Bomb.IsIndicatorPresent("FRK");
            case 'E': return Bomb.GetOffIndicators().Count() == 1;
            case 'F': return Bomb.GetPorts().Distinct().Count() > 1;
            case 'G': return Bomb.GetBatteryCount() >= 2;
            case 'H': return Bomb.GetBatteryCount() < 2;
            case 'I': return Bomb.GetSerialNumberNumbers().Last() % 2 == 1;
            case 'J': return Bomb.GetBatteryCount() > 4;
            case 'K': return Bomb.GetOnIndicators().Count() == 1;
            case 'L': return Bomb.GetIndicators().Count() > 2;
            case 'M': return Bomb.GetPorts().Distinct().Count() == Bomb.GetPortCount();
            case 'N': return Bomb.GetBatteryHolderCount() > 2;
            case 'O': return Bomb.GetOnIndicators().Count() > 0 && Bomb.GetOffIndicators().Count() > 0;
            case 'P': return Bomb.GetPorts().Contains("Parallel");
            case 'Q': return Bomb.GetPortCount() == 2;
            case 'R': return Bomb.GetPorts().Contains("PS2");
            case 'S': return Bomb.GetSerialNumberNumbers().Sum() > 10;
            case 'T': return Bomb.IsIndicatorPresent("MSA");
            case 'U': return Bomb.GetBatteryHolderCount() == 1;
            case 'V': return Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'W': return Bomb.GetIndicators().Count() == 0;
            case 'X': return Bomb.GetIndicators().Count() == 1;
            case 'Y': return Bomb.GetPortCount() > 5;
            case 'Z': return Bomb.GetPortCount() < 2;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetOrangeBoolean(char letter, int streak, char prevLetter)
    {
        // Prepare stuff
        int keyNumber = (streak * 7) % 100;
        string vowels = "AEIOU" + (Bomb.GetOnIndicators().Count() >= 3 && Bomb.GetOffIndicators().Count() == 0 ? "WY" : "");
        bool switchOddEven = Bomb.GetSerialNumberLetters().Any(x => "XZ".Contains(x));

        switch (letter)
        {
            case 'A': return Bomb.GetSerialNumberLetters().Any(x => vowels.Contains(x));
            case 'B': return Bomb.GetBatteryCount() > 3;
            case 'C': return Bomb.GetPorts().Contains("Parallel");
            case 'D': return Bomb.GetPortPlateCount() > 2;
            case 'E': return Bomb.GetSerialNumber().Any(x => "2357".Contains(x));
            case 'F': return Bomb.GetPorts().Contains("StereoRCA");
            case 'G': return vowels.Contains(prevLetter);
            case 'H': return keyNumber > 11;
            case 'I': return Bomb.IsIndicatorOn("BOB");
            case 'J': return startDayOfWeek == "Wednesday";
            case 'K': return Bomb.GetSolvedModuleIDs().Count() < 6;
            case 'L': return keyNumber % 2 == 0 ^ switchOddEven;
            case 'M': return !Bomb.GetPortPlates().Any(x => x.Length == 0);
            case 'N': return Bomb.GetSolvableModuleIDs().Count() - Bomb.GetSolvedModuleIDs().Count() < 5;
            case 'O': return Bomb.GetSerialNumberLetters().Any(x => "DOUBLE".Contains(x));
            case 'P': return Bomb.IsPortPresent(Port.DVI);
            case 'Q': return Bomb.GetSerialNumberLetters().Count() > Bomb.GetSerialNumberNumbers().Count();
            case 'R': return Bomb.GetSerialNumberNumbers().Distinct().Count(x => x % 2 == (switchOddEven ? 0 : 1)) >= 2;
            case 'S': return Bomb.GetPorts().Distinct().Count() == Bomb.GetPortCount();
            case 'T': return "PREVIOUS".Contains(prevLetter);
            case 'U': return ((int)Bomb.GetTime() / 60) % 2 == 0 ^ switchOddEven;
            case 'V': return Bomb.GetSolvedModuleIDs().Count() == 5;
            case 'W': return keyNumber == Bomb.GetBatteryCount();
            case 'X': return keyNumber < 12;
            case 'Y': return keyNumber < 65;
            case 'Z': return false;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetYellowBoolean(char letter, string prevLetters, string prevLettersSinceStrike)
    {
        string leftLetters = "DWMHUL";
        string downLetters = "CVJOSXE";
        string upLetters = "APTFQYK";
        string rightLetters = "BNIRGZ";

        switch (letter)
        {
            case 'A': return false;
            case 'B': return prevLetters.Length > 0 && leftLetters.Contains(prevLetters.Last());
            case 'C': return Bomb.GetSerialNumberNumbers().Last() == 3;
            case 'D': return prevLettersSinceStrike.Length > 0 && prevLettersSinceStrike[0] == letter;
            case 'E': return Bomb.IsIndicatorOn("SIG");
            case 'F': return !Bomb.GetPorts().Contains("PS2");
            case 'G': return prevLettersSinceStrike.Length > 0 && !prevLettersSinceStrike.Any(x => downLetters.Contains(x));
            case 'H': return Bomb.GetPorts().Contains("Serial");
            case 'I': return !Bomb.GetModuleIDs().Any(x => !Bomb.GetSolvableModuleIDs().Contains(x));
            case 'J': return prevLetters.Length > 0 && downLetters.Contains(prevLetters.Last());
            case 'K': return true;
            case 'L': return Bomb.GetBatteryCount() == 0;
            case 'M': return Bomb.GetBatteryHolderCount() < 3;
            case 'N': return prevLettersSinceStrike.Length > 0 && prevLettersSinceStrike[0] == letter;
            case 'O': return Bomb.GetSerialNumberLetters().Contains('O');
            case 'P': return Bomb.GetSerialNumberLetters().Count() == 4;
            case 'Q': return prevLetters.Length > 0 && rightLetters.Contains(prevLetters.Last());
            case 'R': return Bomb.IsIndicatorOff("CLR");
            case 'S': return true;
            case 'T': return Bomb.GetBatteryCount() % 2 == 0;
            case 'U': return !Bomb.GetModuleNames().Any(x => x[0] == 'Y');
            case 'V': return prevLetters.Length > 0 && upLetters.Contains(prevLetters.Last());
            case 'W': return Bomb.GetPortPlateCount() == 0;
            case 'X': return prevLettersSinceStrike.Length > 0 && prevLettersSinceStrike[0] == letter;
            case 'Y': return prevLettersSinceStrike.Length > 0 && !prevLettersSinceStrike.Any(x => upLetters.Contains(x));
            case 'Z': return false;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetGreenBoolean(char letter)
    {
        switch (letter)
        {
            case 'A': return Bomb.GetBatteryHolderCount() + Bomb.GetPortPlateCount() < 4;
            case 'B': return Bomb.GetPortPlates().Any(x => x.Length == 4);
            case 'C': return Bomb.GetSerialNumberNumbers().Sum() % 2 == 0;
            case 'D': return Bomb.GetOnIndicators().Count() > Bomb.GetOffIndicators().Count();
            case 'E': return Bomb.GetBatteryCount(Battery.AA) == 4;
            case 'F': return Bomb.GetPortPlateCount() < 2;
            case 'G': return Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'H': return Bomb.GetOffIndicators().Count() > Bomb.GetBatteryCount();
            case 'I': return Bomb.GetSerialNumberNumbers().Last() % 2 == 1;
            case 'J': return Bomb.GetSerialNumberLetters().Any(x => "PLAYFAIR".Contains(x));
            case 'K': return Bomb.GetSerialNumberLetters().Count() < Bomb.GetPortPlateCount();
            case 'L': return (_BASE36ALPHABET.IndexOf(Bomb.GetSerialNumber()[2]) + _BASE36ALPHABET.IndexOf(Bomb.GetSerialNumber()[5])) % 2 == 0;
            case 'M': return Bomb.GetPortPlates().Any(x => x.Contains("Parallel") && x.Contains("Serial"));
            case 'N': return IsPrime(Bomb.GetPortCount());
            case 'O': return Bomb.GetBatteryHolderCount() == 3;
            case 'P': return !Bomb.GetPorts().Contains("StereoRCA");
            case 'Q': return Bomb.GetPortCount(Port.DVI) > Bomb.GetBatteryCount();
            case 'R': return !Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'S': return Bomb.GetPortPlates().Count() > 1;
            case 'T': return _BASE36ALPHABET.IndexOf(Bomb.GetSerialNumberLetters().ElementAt(1)) % 2 == 0;
            case 'U': return Bomb.GetBatteryCount(Battery.D) == 3;
            case 'V': return Bomb.GetSerialNumberNumbers().Last() % 2 == 0;
            case 'W': return Bomb.GetPortCount(Port.RJ45) > 2;
            case 'X': return _BASE36ALPHABET.IndexOf(Bomb.GetSerialNumberLetters().ElementAt(0)) % 2 == 1;
            case 'Y': return Bomb.GetBatteryCount() == 5;
            case 'Z': return Bomb.GetSerialNumberNumbers().Sum() > 17;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetJadeBoolean(char letter, int streak, string prevLetters)
    {
        bool unknown = streak % 2 == 1; // Yeah... I can just do this...
        prevLetters = prevLetters.PadLeft(2, '?');
        prevLetters = prevLetters.Substring(prevLetters.Length - 2);
        switch (letter)
        {
            case 'A':
                if (streak % 3 == 2) return false;
                else if (streak % 3 == 1) return true;
                else return unknown;
            case 'B':
                if (Bomb.GetModuleNames().Any(x => "Bamboozled Again,Ultimate Cycle,UltraStores".Split(',').Contains(x))) return true;
                else if (Bomb.GetModuleNames().Any(x => "Question Mark,Astrology".Split(',').Contains(x))) return unknown;
                else return false;
            case 'C':
                if ("2357".Contains(Bomb.GetSerialNumber()[5])) return false;
                else if ("0149".Contains(Bomb.GetSerialNumber()[5])) return true;
                else return unknown;
            case 'D':
                if (prevLetters.Contains('?') || prevLetters.Select(x => _BASE36ALPHABET.IndexOf(x)).Sum() % 3 == 0) return unknown;
                else if (prevLetters.Select(x => _BASE36ALPHABET.IndexOf(x)).Sum() % 3 == 2) return false;
                else return true;
            case 'E':
                if ("Monday,Friday".Split(',').Contains(DateTime.Now.DayOfWeek.ToString())) return false;
                else if ("Saturday,Sunday".Split(',').Contains(DateTime.Now.DayOfWeek.ToString())) return true;
                else return unknown;
            case 'F':
                if (Bomb.GetOnIndicators().Count() > Bomb.GetOffIndicators().Count()) return false;
                else if (Bomb.GetOnIndicators().Count() == Bomb.GetOffIndicators().Count()) return true;
                else return unknown;
            case 'G':
                if (Bomb.GetPortCount() == 0) return false;
                else if (Bomb.GetSolvedModuleIDs().Count() % Bomb.GetPortCount() == 0) return unknown;
                else return true;
            case 'H':
                if (!("BCDEGKPTVZ".Contains(Bomb.GetSerialNumber()[3]) ^ "BCDEGKPTVZ".Contains(Bomb.GetSerialNumber()[4]))) return true;
                else if ("BCDEGKPTVZ".Contains(Bomb.GetSerialNumber()[3])) return false;
                else return unknown;
            case 'I':
                if (Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Sum() < 72) return false;
                else if (Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Sum() > 106) return true;
                else return unknown;
            case 'J':
                if (Bomb.GetSerialNumberNumbers().Count() == 2) return false;
                else if (Bomb.GetSerialNumberNumbers().Count() == 3) return unknown;
                else return true;
            case 'K': return Bomb.GetBatteryCount() > 2;
            case 'L': return Bomb.GetIndicators().Any(x => "FRQ TRN".Contains(x));
            case 'M': return Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'N': return Bomb.IsPortPresent(Port.RJ45);
            case 'O': return Bomb.GetSerialNumberNumbers().Last() % 2 == 1;
            case 'P': return Bomb.GetOnIndicators().Count() > Bomb.GetOffIndicators().Count();
            case 'Q': return Bomb.GetPorts().Contains("Parallel");
            case 'R': return Bomb.GetPorts().Contains("StereoRCA");
            case 'S': return Bomb.IsIndicatorOn("BOB");
            case 'T': return Bomb.GetBatteryCount(Battery.D) >= 1;
            case 'U': return Bomb.IsIndicatorOff("FRK");
            case 'V': return Bomb.GetBatteryCount() % 2 == 0;
            case 'W': return Bomb.GetSerialNumberNumbers().Last() > 5;
            case 'X': return Bomb.GetPortCount() > 2;
            case 'Y': return Bomb.IsIndicatorPresent("SIG");
            case 'Z': return Bomb.IsPortPresent(Port.DVI);
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetCyanBoolean(char letter)
    {
        switch (letter)
        {
            case 'A': return Bomb.GetOffIndicators().Count() > Bomb.GetBatteryCount();
            case 'B': return Bomb.GetPortCount(Port.RJ45) > 2;
            case 'C': return Bomb.GetPortCount(Port.StereoRCA) == 0;
            case 'D': return Bomb.GetBatteryHolderCount() == 3;
            case 'E': return Bomb.IsIndicatorOn("FRK");
            case 'F': return Bomb.GetPortCount(Port.PS2) > 0;
            case 'G': return Bomb.GetPortPlateCount() < 2;
            case 'H': return Bomb.GetBatteryCount(Battery.D) == 3;
            case 'I': return Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'J': return Bomb.GetPortPlates().Any(x => x.Contains("Parallel") && x.Contains("Serial"));
            case 'K': return Bomb.IsIndicatorOff("CAR");
            case 'L': return Bomb.GetPortPlateCount() + Bomb.GetBatteryHolderCount() < 4;
            case 'M': return Bomb.GetBatteryCount() == 5;
            case 'N': return Bomb.GetSerialNumberNumbers().Last() % 2 == 1;
            case 'O': return Bomb.GetPortCount(Port.DVI) > Bomb.GetBatteryCount(Battery.D);
            case 'P': return Bomb.IsIndicatorOn("BOB");
            case 'Q': return !Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'R': return Bomb.GetBatteryCount(Battery.AA) == 4;
            case 'S': return Bomb.GetSerialNumberLetters().Count() < Bomb.GetPortPlateCount();
            case 'T': return Bomb.GetPortPlateCount() > 1;
            case 'U': return Bomb.GetSerialNumberNumbers().Sum() > 17;
            case 'V': return Bomb.IsIndicatorOff("IND");
            case 'W': return Bomb.GetOnIndicators().Count() > Bomb.GetOffIndicators().Count();
            case 'X': return Bomb.GetModuleNames().Any(x => "Backdoor Keypad,Logic,Double Expert,Yellow Arrows,Fast Playfair Cipher,Negation,Blockbusters,Cruel Boolean Wires,Boolean Wires,Metamorse,The Missing Letter".Split(',').Contains(x));
            case 'Y': return Bomb.GetSerialNumberNumbers().Count() > Bomb.GetOnIndicators().Count();
            case 'Z': return Bomb.GetModuleNames().Count(x => "D,Simon's Sums,Cruel Boolean Wires,Modulo Maze,S,Terminology,Simon's Scytale,Fractionated Morse Cipher,Cubic Wires".Split(',').Contains(x)) >= 2;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetBlueBoolean(char letter, int streak, string prevLetters, int startMinutes)
    {
        bool unknown = streak % 2 == 1; // Yeah... I can just do this...
        prevLetters = prevLetters.PadLeft(2, '?');
        prevLetters = prevLetters.Substring(prevLetters.Length - 2);

        int[] lucasNumbers = { 2, 1, 3, 4, 7, 11, 18, 29, 47, 76, 123, 199, 322, 521 };
        int[] fibonacciNumbers = { 0, 1, 1, 2, 3, 5, 8, 13, 21, 34, 55, 89, 144, 233, 377 };

        switch (letter)
        {
            case 'A':
                long temp64 = 0;
                for (int i = 0; i < 6; i++)
                {
                    temp64 = temp64 * 36 + _BASE36ALPHABET.IndexOf(Bomb.GetSerialNumber()[i]);
                }
                temp64 %= 9157;
                if (temp64 > 7919) return unknown;
                else if (IsPrime((int)temp64)) return true;
                else return false;
            case 'B':
                int extremeCount = Bomb.GetModuleIDs().Count(x => "bamboozledAgain,beanboozledAgain,BellOfTioModule,cruelSynesthesia,decay,identifrac,mislocation,TheOctadecayotton,omegaForget,rngCrystal,spectreMaze,simonSwindles,UltraStores,vigilantPsycho".Split(',').Contains(x));
                int vanillaCount = Bomb.GetModuleIDs().Count(x => "BigButton,NeedyCapacitor,Venn,Keypad,NeedyKnob,Maze,Memory,Morse,Password,Simon,NeedyVentGas,WhosOnFirst,Wires,WireSequence".Split(',').Contains(x));
                if (extremeCount * vanillaCount > 600) return unknown;
                else if (lucasNumbers.Any(x => Math.Abs(extremeCount * vanillaCount - x) <= 20)) return true;
                else return false;
            case 'C':
                if (Bomb.GetBatteryHolderCount() == 0) return unknown;
                else if ((double)Bomb.GetBatteryCount() / Bomb.GetBatteryHolderCount() < 1.4999) return true;
                else return false;
            case 'D':
                return lucasNumbers.Union(fibonacciNumbers).Any(y => y == Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Sum());
            case 'E':
                return Bomb.GetSolvedModuleIDs().Count() * 2 > Bomb.GetSolvableModuleIDs().Count();
            case 'F':
                if ((Bomb.IsIndicatorPresent("FRK") || Bomb.IsIndicatorPresent("FRQ")) && Bomb.GetSerialNumber().Any(x => "F0X".Contains(x))) return true;
                else if ((Bomb.IsIndicatorPresent("FRK") || Bomb.IsIndicatorPresent("FRQ")) || Bomb.GetSerialNumber().Any(x => "F0X".Contains(x))) return unknown;
                else return false;
            case 'G':
                return !Bomb.GetModuleNames().Any(x => x.Length == 1);
            case 'H':
                if (Bomb.GetSerialNumber().Contains("H") && !Bomb.IsIndicatorPresent("SIG")) return true;
                else if (Bomb.GetSerialNumber().Contains("H") || !Bomb.IsIndicatorPresent("SIG")) return unknown;
                else return false;
            case 'I':
                if (prevLetters.Contains('?')) return unknown;
                else if (prevLetters.Any(x => Bomb.GetSerialNumber().Contains(x))) return true;
                else return false;
            case 'J':
                if (Bomb.GetModuleNames().Contains("Boolean Wires") && Bomb.GetModuleNames().Contains("RGB Arithmetic")) return true;
                else if (Bomb.GetModuleNames().Contains("Boolean Wires") || Bomb.GetModuleNames().Contains("RGB Arithmetic")) return unknown;
                else return false;
            case 'K':
                if ("ACEFJKMOQRSUXZ".Contains(Bomb.GetSerialNumberLetters().First())) return true;
                else if ("BGNPTVW".Contains(Bomb.GetSerialNumberLetters().First())) return unknown;
                else return false;
            case 'L':
                if (Bomb.IsIndicatorOn("BOB")) return true;
                else if (Bomb.IsIndicatorOff("BOB")) return unknown;
                else return false;
            case 'M':
                if (Bomb.IsIndicatorOn("SND")) return unknown;
                else if (Bomb.IsIndicatorOff("SND")) return true;
                else return false;
            case 'N':
                if (startDayOfMonth > 28) return unknown;
                else if (startDayOfMonth % 2 == 1) return true;
                else return false;
            case 'O':
                if (Bomb.GetModuleNames().Contains("OmegaForget") && Bomb.GetModuleNames().Contains("OmegaDestroyer")) return true;
                else if (Bomb.GetModuleNames().Contains("OmegaForget") || Bomb.GetModuleNames().Contains("OmegaDestroyer")) return unknown;
                else return false;
            case 'P':
                if (startDayOfMonth > 28 || prevLetters.Contains('?')) return unknown;
                else if (prevLetters.Contains(_BASE36ALPHABET[startDayOfMonth])) return false;
                else return true;
            case 'Q':
                return Bomb.GetModuleNames().Count() >= 47;
            case 'R':
                if (!Bomb.GetModuleNames().Contains("hexOS") && !Bomb.GetModuleNames().Contains("Worse Venn Diagram")) return true;
                else if (!Bomb.GetModuleNames().Contains("hexOS") || !Bomb.GetModuleNames().Contains("Worse Venn Diagram")) return unknown;
                else return false;
            case 'S':
                if (IsPrime(Bomb.GetModuleNames().Count(x => x.Contains("Simon"))) && Bomb.GetModuleNames().Contains("Simon's Ultimate Showdown")) return true;
                else if (IsPrime(Bomb.GetModuleNames().Count(x => x.Contains("Simon"))) || Bomb.GetModuleNames().Contains("Simon's Ultimate Showdown")) return unknown;
                else return false;
            case 'T':
                if (Bomb.GetModuleIDs().Any(x => "lgndMorseIdentification,boozleglyphIdentification,PlantIdentification,PickupIdentification,EmotiguyIdentification,arsGoetiaIdentification,miiIdentification,xelCustomerIdentification,spongebobBirthdayIdentification,DrDoctorModule,Phosphorescence,phones".Split(',').Contains(x))) return true;
                else if (Bomb.GetModuleIDs().Contains("identificationCrisis")) return unknown;
                else return false;
            case 'U':
                if (Bomb.GetModuleIDs().Any(x => "WordSearchModule,ultimateCipher,Alphabetize,greenArrowsModule,yellowArrowsModule,sphere,unfairsRevenge,WhosOnFirst,WhatsOnSecond,blueArrowsModule,orangeCipher,unfairCipher,romanArtModule".Split(',').Contains(x))) return true;
                else if (Bomb.GetModuleIDs().Contains("unfairsRevengeCruel")) return unknown;
                else return false;
            case 'V':
                return Bomb.GetPortCount() < Bomb.GetBatteryCount();
            case 'W':
                if (Bomb.GetModuleNames().Contains("D") && Bomb.GetModuleNames().Contains("Simon's Sums")) return true;
                else if (Bomb.GetModuleNames().Contains("D") || Bomb.GetModuleNames().Contains("Simon's Sums")) return unknown;
                else return false;
            case 'X':
                int temp = (int)Math.Pow(1.08, Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Sum());
                temp %= 10;
                return lucasNumbers.Contains(temp);
            case 'Y':
                int moduleCount = Bomb.GetModuleIDs().Count();
                if (moduleCount > 600) return unknown;
                else if (fibonacciNumbers.Any(x => Math.Abs(moduleCount - x) <= 4) && lucasNumbers.Any(x => Math.Abs(moduleCount - x) <= 2)) return true;
                else if (fibonacciNumbers.Any(x => Math.Abs(moduleCount - x) <= 4) || lucasNumbers.Any(x => Math.Abs(moduleCount - x) <= 2)) return unknown;
                else return false;
            case 'Z':
                if (startMinutes > 600) return unknown;
                else if (fibonacciNumbers.Union(lucasNumbers).Any(x => Math.Abs(startMinutes - x) <= 5)) return true;
                else return false;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetVioletBoolean(char letter, float startBombTime)
    {
        switch (letter)
        {
            case 'A': return Bomb.GetSerialNumberLetters().Any(x => "AEIOU".Contains(x));
            case 'B': return Bomb.GetBatteryCount(Battery.D) > 1;
            case 'C': return Bomb.GetSerialNumberNumbers().Last() % 2 == 0;
            case 'D': return Bomb.GetModuleNames().Count() % 2 == 0;
            case 'E': return Bomb.GetModuleIDs().Contains("MemoryV2");
            case 'F': return Bomb.IsIndicatorOn("BOB");
            case 'G': return Bomb.IsIndicatorOff("CAR");
            case 'H': return Bomb.GetBatteryCount() == 0;
            case 'I': return Bomb.GetBatteryCount(Battery.AA) == 2;
            case 'J': return IsPrime(Bomb.GetModuleIDs().Count());
            case 'K': return Bomb.GetTime() < startBombTime / 2;
            case 'L': return Bomb.IsPortPresent("Parallel");
            case 'M': return Bomb.IsPortPresent("Serial");
            case 'N': return Bomb.IsDuplicatePortPresent();
            case 'O': return Bomb.IsIndicatorOff("MSA");
            case 'P': return Bomb.IsIndicatorOn("FRQ");
            case 'Q': return true;
            case 'R': return Bomb.GetModuleIDs().Count() % 3 == 0;
            case 'S': return Bomb.GetModuleIDs().Count() > Mathf.Floor(startBombTime / 60);
            case 'T': return Bomb.GetModuleIDs().Count() > 71;
            case 'U': return Bomb.GetSolvedModuleIDs().Count() * 2 > Bomb.GetSolvableModuleIDs().Count();
            case 'V': return Bomb.GetSolvedModuleIDs().Count() % 2 == 0;
            case 'W': return Bomb.IsPortPresent("PS2");
            case 'X': return Bomb.IsPortPresent("StereoRCA");
            case 'Y': return Bomb.GetOnIndicators().Count() == Bomb.GetOffIndicators().Count();
            case 'Z': return Bomb.GetIndicators().Count() == 0;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }

    }
    public bool GetMagentaBoolean(char letter, string sequence)
    {
        if ("HIKNP".Contains(letter) && sequence.Length < 5) return false;
        if (sequence.Length == 0) return false;
        char prevLetter = sequence.Last();
        sequence = sequence.PadLeft(5, '?');
        sequence = sequence.Substring(sequence.Length - 5, 4);

        Dictionary<char, string> morseDictionary = new Dictionary<char, string>
        {
            {'E', "."},
            {'T', "-"},
            {'I', ".."},
            {'A', ".-"},
            {'N', "-."},
            {'M', "--"},
            {'S', "..."},
            {'U', "..-"},
            {'R', ".-."},
            {'W', ".--"},
            {'D', "-.."},
            {'K', "-.-"},
            {'G', "--."},
            {'O', "---"},
            {'H', "...."},
            {'V', "...-"},
            {'F', "..-."},
            {'L', ".-.."},
            {'P', ".--."},
            {'J', ".---"},
            {'B', "-..."},
            {'X', "-..-"},
            {'C', "-.-."},
            {'Y', "-.--"},
            {'Z', "--.."},
            {'Q', "--.-"},
        };

        switch (letter)
        {
            case 'A': return "AEIOU".Contains(prevLetter);
            case 'B': return morseDictionary[prevLetter][0] == '.';
            case 'C': return morseDictionary[prevLetter].Count(x => x == '.') == morseDictionary[prevLetter].Count(x => x == '-');
            case 'D': return morseDictionary[prevLetter][0] == '-';
            case 'E': return morseDictionary[prevLetter].Length <= 2;
            case 'F': return morseDictionary[prevLetter].Length % 2 == 1;
            case 'G': return "TMO".Contains(prevLetter);
            case 'H': return sequence.Count(x => x == prevLetter) == 1;
            case 'I': return sequence.Last() == prevLetter;
            case 'J': return _BASE36ALPHABET.IndexOf(prevLetter) <= 22;
            case 'K': return sequence[1] == prevLetter;
            case 'L': return morseDictionary[prevLetter].Count(x => x == '.') < morseDictionary[prevLetter].Count(x => x == '-');
            case 'M': return morseDictionary[prevLetter].Length % 2 == 0;
            case 'N': return sequence[0] == prevLetter;
            case 'O': return prevLetter == 'O';
            case 'P': return sequence[2] == prevLetter;
            case 'Q': return morseDictionary[prevLetter].Length == 3;
            case 'R': return morseDictionary[prevLetter].Count(x => x == '.') != morseDictionary[prevLetter].Count(x => x == '-');
            case 'S': return morseDictionary[prevLetter].Length == 2;
            case 'T': return morseDictionary[prevLetter].Length > 2;
            case 'U': return morseDictionary[prevLetter].Count(x => x == '.') > morseDictionary[prevLetter].Count(x => x == '-');
            case 'V': return !"AEIOU".Contains(prevLetter);
            case 'W': return "EISH".Contains(prevLetter);
            case 'X': return _BASE36ALPHABET.IndexOf(prevLetter) > 22;
            case 'Y': return morseDictionary[prevLetter].Length == 4;
            case 'Z': return morseDictionary[prevLetter].Length == 1;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }
    }
    public bool GetRoseBoolean(char letter, char prevLetter)
    {
        if (prevLetter == '?' && "ABDEFGJLNOQRSVYZ".Contains(letter)) return false;

        int B = Bomb.GetBatteryCount();
        int BH = Bomb.GetBatteryHolderCount();
        int P = Bomb.GetPortCount();
        int PP = Bomb.GetPortPlateCount();
        int I = Bomb.GetIndicators().Count();
        int LI = Bomb.GetOnIndicators().Count();
        int UI = Bomb.GetOffIndicators().Count();
        int[] S = Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Select(x => x >= 10 ? x - 9 : x).ToArray();
        int A = _BASE36ALPHABET.IndexOf(prevLetter) - 9;

        Dictionary<char, string[]> wordList = new Dictionary<char, string[]>
        {
            {'A', "Benzyls,Blotchy,Boskier,Bowline,Bylined".Split(',')},
            {'B', "Cigaret,Compend,Craping,Cypsela,Coryzas".Split(',')},
            {'C', "Dvornik,Daimons,Dowager,Disgown,Diapers".Split(',')},
            {'D', "Enzymic,Epitaxy,Earshot,Escalop,Elusion".Split(',')},
            {'E', "Figwort,Fatbird,Fustian,Farting,Fibular".Split(',')},
            {'F', "Gliomas,Gourami,Garbled,Ghosted,Gabions".Split(',')},
            {'G', "Hacklet,Hepcats,Harmful,Heliast,Hatsful".Split(',')},
            {'H', "Infuser,Isotype,Isolead,Indoxyl,Ignored".Split(',')},
            {'I', "Jostler,Journey,Jarldom,Junkers,Juvenal".Split(',')},
            {'J', "Knavish,Kurbash,Krypton,Kilorad,Kampong".Split(',')},
            {'K', "Lousing,Lacunes,Lumined,Loudest,Lanugos".Split(',')},
            {'L', "Mundify,Matzohs,Misgave,Maidens,Mopiest".Split(',')},
            {'M', "Nebular,Nuchals,Nilgaus,Nervous,Nuclear".Split(',')},
            {'N', "Obelism,Oviduct,Oestrum,Outsize,Outrage".Split(',')},
            {'O', "Plasmid,Pudgily,Pliancy,Patched,Pelvics".Split(',')},
            {'P', "Querida,Quatres,Quoined,Quartes,Quinate".Split(',')},
            {'Q', "Rowdily,Ribands,Ratings,Rashing,Richest".Split(',')},
            {'R', "Smokily,Stomped,Synovia,Snatchy,Spewing".Split(',')},
            {'S', "Tombing,Tequila,Truckie,Tearful,Tunicle".Split(',')},
            {'T', "Unshape,Unlimed,Unmacho,Unoiled,Umpires".Split(',')},
            {'U', "Varnish,Vapidly,Varlets,Versant,Vestral".Split(',')},
            {'V', "Waltzed,Wrongly,Washier,Warking,Wurleys".Split(',')},
            {'W', "Xylomas,Xylogen,Xenopus,Xerotic,Xanthic".Split(',')},
            {'X', "Yachted,Yuckier,Yawners,Youthen,Yelping".Split(',')},
            {'Y', "Zealots,Zaniest,Zebrina,Zonulet,Zealous".Split(',')},
            {'Z', "Asklent,Adviser,Anglify,Adopter,Aspired".Split(',')},
        };

        int result = 0;
        switch (letter)
        {
            case 'A': result = A - A; break;
            case 'B': result = S[4] * (A - BH); break;
            case 'C': result = I * S[1]; break;
            case 'D': result = A + (S[0] * S[3]); break;
            case 'E': result = A + A; break;
            case 'F': result = S[4] - A; break;
            case 'G': result = 19 + A; break;
            case 'H': result = 1 + BH; break;
            case 'I': result = S[2] * S[2] * 17; break;
            case 'J': result = S[5] * A; break;
            case 'K': result = 6 * BH; break;
            case 'L': result = A - 7 - LI; break;
            case 'M': result = S[2] * BH; break;
            case 'N': result = A; break;
            case 'O': result = S[2] - A + 8; break;
            case 'P': result = S[2] - P; break;
            case 'Q': result = A + A; break;
            case 'R': result = UI - A; break;
            case 'S': result = I * A; break;
            case 'T': result = S[3] - UI; break;
            case 'U': result = PP; break;
            case 'V': result = A + P - LI; break;
            case 'W': result = S[0] - UI - B; break;
            case 'X': result = 17 * BH; break;
            case 'Y': result = (B - A) * 14; break;
            case 'Z': result = A * A; break;
            default: throw new Exception("A non-letter \"" + letter + "\" was attempted to be inputted");
        }

        result = Math.Abs(result) % 5;

        return ((wordList[letter][result][0] == 'Y' ? -1 : 0) 
            + wordList[letter][result].Count(x => "AEIOUY".ContainsIgnoreCase("" + x)) 
            + Bomb.GetSerialNumber().Select(x => _BASE36ALPHABET.IndexOf(x)).Sum()) 
            % 2 == 1;
    }

    private bool IsPrime(int x)
    {
        if (x < 2) return false; // 1 and 0 are not prime by definition
        for (int i = 2; i < Math.Sqrt(x) + 1; i++)
        {
            if (x % i == 0) return false;
        }
        return true;
    }
}
