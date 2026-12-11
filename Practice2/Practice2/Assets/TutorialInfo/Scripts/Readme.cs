using System;
using UnityEngine;

// Стандартная памятка шаблона Unity: хранит данные для Inspector, в полёте не участвует.
public class Readme : ScriptableObject
{
    public Texture2D icon;
    public string title;
    public Section[] sections;
    public bool loadedLayout;

    // Один раздел памятки с заголовком, текстом и необязательной ссылкой.
    [Serializable]
    public class Section
    {
        public string heading, text, linkText, url;
    }
}
