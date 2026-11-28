using System;
using System.Globalization;
using System.Reflection;
using NppOmniMark.Core.Configuration;
using Xunit;

namespace NppOmniMark.Tests
{
    public sealed class LocalizationTests
    {
        [Theory]
        [InlineData("es-ES", "es")]
        [InlineData("en-US", "en")]
        [InlineData("fr-FR", "fr")]
        [InlineData("de-DE", "de")]
        [InlineData("ca-ES", "ca")]
        [InlineData("it-IT", "it")]
        [InlineData("pt-BR", "pt")]
        [InlineData("zh-CN", "zh")]
        [InlineData("ru-RU", "ru")]
        [InlineData("ja-JP", "ja")]
        [InlineData("ko-KR", "ko")]
        [InlineData("nl-NL", "en")]
        public void ResolvesSystemCultureToExpectedLanguageCode(string cultureName, string expectedCode)
        {
            string actual = Localization.GetEffectiveLanguageCode(AppLanguage.Auto, new CultureInfo(cultureName));
            Assert.Equal(expectedCode, actual);
        }

        [Fact]
        public void AllTwelveEmbeddedLocalesPopulateEveryStringProperty()
        {
            PropertyInfo[] stringProps = typeof(LocalizedStrings).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            AppLanguage[] allLanguages =
            {
                AppLanguage.Spanish,
                AppLanguage.English,
                AppLanguage.Valencian,
                AppLanguage.French,
                AppLanguage.German,
                AppLanguage.Catalan,
                AppLanguage.Italian,
                AppLanguage.Portuguese,
                AppLanguage.SimplifiedChinese,
                AppLanguage.Russian,
                AppLanguage.Japanese,
                AppLanguage.Korean
            };

            foreach (AppLanguage lang in allLanguages)
            {
                LocalizedStrings table = Localization.Get(lang);
                Assert.NotNull(table);
                Assert.False(string.IsNullOrWhiteSpace(table.FormatHardwareAccelerationChangedMessage(true)));
                Assert.False(string.IsNullOrWhiteSpace(table.FormatHardwareAccelerationChangedMessage(false)));

                foreach (PropertyInfo prop in stringProps)
                {
                    if (prop.PropertyType == typeof(string))
                    {
                        string val = (string)prop.GetValue(table);
                        Assert.False(string.IsNullOrWhiteSpace(val), $"Missing string '{prop.Name}' for {lang}");
                    }
                }
            }
        }
    }
}
