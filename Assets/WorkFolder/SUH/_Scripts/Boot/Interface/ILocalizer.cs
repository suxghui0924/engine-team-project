namespace WorkFolder.SUH._Scripts.Boot.Interface
{
    public interface ILocalizer
    {
        event System.Action Changed;

        Language Current { get; }

        string Get(string key);
        void SetLanguage(Language language);
    }
}
