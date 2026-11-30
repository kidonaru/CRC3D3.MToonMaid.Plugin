namespace CRC3D3.MToonMaid.Plugin
{
    public static class CharacterNames
    {
        public static string Display(string lastName, string firstName, string guid)
        {
            if (string.IsNullOrEmpty(lastName))
            {
                return !string.IsNullOrEmpty(firstName)
                    ? firstName
                    : !string.IsNullOrEmpty(guid) ? guid : "(名前なし)";
            }

            if (string.IsNullOrEmpty(firstName) || lastName == firstName)
            {
                return lastName;
            }

            return lastName + " " + firstName;
        }
    }
}
