using TMPro;
using UnityEngine;

public class SubtitleManager : MonoBehaviour
{
    public TextMeshProUGUI subtitle;

    public void Text1()
    {
        subtitle.text = "Taťka: Proč bereš ty klíče?";
    }

    public void Text2()
    {
        subtitle.text = "Mamka: Kam si myslíš že jdeš?";
    }

    public void Text3()
    {
        subtitle.text = "Aoi: Pryč, jdu pryč.";
    }

    public void Text4()
    {
        subtitle.text = "Taťka: Na to ani nemysli.";
    }

    public void Text5()
    {
        subtitle.text = "Aoi: Pápá.";
    }

    public void Clear()
    {
        subtitle.text = "";
    }
}