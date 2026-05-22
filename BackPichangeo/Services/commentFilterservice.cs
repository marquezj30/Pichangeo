using System.Text.RegularExpressions;

namespace BackPichangeo.Services
{
    public interface ICommentFilterService
    {
        bool containsInappropriateContent(string comment);
        string sanitizeComment(string comment);
    }

    public class CommentFilterService : ICommentFilterService
    {
        private readonly List<string> _bannedWords =
        [
            "idiota", "estupido", "imbecil", "maldito",
            "basura", "inutil", "mierda", "pendejo",
            "imbécil", "estúpido",
        ];

        public bool containsInappropriateContent(string comment)
        {
            var lower = comment.ToLower();
            return _bannedWords.Any(w => lower.Contains(w));
        }

        public string sanitizeComment(string comment)
        {
            var result = comment;
            foreach (var word in _bannedWords)
                result = Regex.Replace(result, word, new string('*', word.Length),
                          RegexOptions.IgnoreCase);
            return result;
        }
    }
}
