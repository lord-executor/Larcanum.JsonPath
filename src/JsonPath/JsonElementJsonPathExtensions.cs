using System.Text.Json;

namespace Larcanum.JsonPath;

/// <summary>
/// JSONPath query extension methods for <see cref="JsonElement"/>.
/// </summary>
public static class JsonElementJsonPathExtensions
{
    extension(JsonElement element)
    {
        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="element"/> and deserializes the single
        /// matching value to <typeparamref name="T"/>.
        /// </summary>
        /// <exception cref="InvalidOperationException">The query matched zero or more than one node.</exception>
        public T Get<T>(string path)
        {
            return element.GetAll(path).Single().Deserialize<T>()!;
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="element"/> and deserializes the first
        /// matching value to <typeparamref name="T"/>, or returns <c>default</c> if there is no match.
        /// </summary>
        public T? GetFirst<T>(string path)
        {
            foreach (var match in element.GetAll(path))
            {
                return match.Deserialize<T>();
            }

            return default;
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="element"/> and returns every matching value.
        /// </summary>
        public IEnumerable<JsonElement> GetAll(string path)
        {
            return JsonPathQuery.Parse(path).Evaluate(element, JsonElementVisitor.Instance);
        }

        /// <summary>
        /// Evaluates <paramref name="path"/> against <paramref name="element"/> and returns every matching
        /// value together with the <see cref="NormalizedPath"/> identifying where in <paramref name="element"/>
        /// it was found.
        /// </summary>
        public IEnumerable<JsonPathMatch<JsonElement>> GetAllWithPaths(string path)
        {
            return JsonPathQuery.Parse(path).EvaluateWithPaths(element, JsonElementVisitor.Instance);
        }
    }
}
