namespace GameInventory.Services
{
    /// <summary>Filters shared by every IGDB query that returns games to the site.</summary>
    public static class IgdbFilters
    {
        /// <summary>IGDB's id for the "Erotic" theme.</summary>
        public const int EroticThemeId = 42;

        /// <summary>
        /// Hides adult games. Add it to a query with "&amp;", e.g. $"where genres = (5) &amp; {NoAdultGames}".
        ///
        ///   • themes   – the "Erotic" theme, which covers almost all adult games.
        ///   • keywords – nsfw (2509), eroge (847), sexually explicit content (57226),
        ///                hentai tales (47599), futanari (54703).
        ///   • name     – explicit titles that nobody has tagged on IGDB yet.
        ///
        /// Broad keywords such as "nudity" and "sexual content" are left out on purpose:
        /// they would also hide games like The Witcher 3 and Grand Theft Auto V.
        /// </summary>
        public const string NoAdultGames =
            "themes != (42) & keywords != (2509,847,57226,47599,54703) & " +
            "name !~ *\"hentai\"* & name !~ *\"futanari\"* & name !~ *\"erotic\"*";
    }
}
