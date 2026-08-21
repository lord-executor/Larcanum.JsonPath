namespace Larcanum.JsonPath.UnitTests;

public class MoviesJson
{
    public const string Value =
        """
        [
            {
                "id": 1,
                "title": "The Godfather",
                "year": 1972,
                "genre": [
                    "Crime",
                    "Drama"
                ],
                "actors": [
                    {
                        "actor_id": 101,
                        "name": "Marlon Brando",
                        "role": "Don Vito Corleone"
                    },
                    {
                        "actor_id": 102,
                        "name": "Al Pacino",
                        "role": "Michael Corleone"
                    }
                ]
            },
            {
                "id": 2,
                "title": "The Avengers",
                "year": 2012,
                "genre": [
                    "Action",
                    "Sci-Fi"
                ],
                "actors": [
                    {
                        "actor_id": 103,
                        "name": "Robert Downey Jr.",
                        "role": "Tony Stark / Iron Man"
                    },
                    {
                        "actor_id": 104,
                        "name": "Scarlett Johansson",
                        "role": "Natasha Romanoff / Black Widow"
                    }
                ]
            },
            {
                "id": 3,
                "title": "Inception",
                "year": 2010,
                "genre": [
                    "Action",
                    "Sci-Fi"
                ],
                "actors": [
                    {
                        "actor_id": 105,
                        "name": "Leonardo DiCaprio",
                        "role": "Cobb"
                    },
                    {
                        "actor_id": 106,
                        "name": "Cillian Murphy",
                        "role": "Robert Fischer"
                    }
                ]
            },
            {
                "id": 4,
                "title": "Titanic",
                "year": 1997,
                "genre": [
                    "Drama",
                    "Romance"
                ],
                "actors": [
                    {
                        "actor_id": 105,
                        "name": "Leonardo DiCaprio",
                        "role": "Jack Dawson"
                    },
                    {
                        "actor_id": 107,
                        "name": "Kate Winslet",
                        "role": "Rose DeWitt Bukater"
                    }
                ]
            },
            {
                "id": 5,
                "title": "Oppenheimer",
                "year": 2023,
                "genre": [
                    "Biography",
                    "Drama",
                    "History"
                ],
                "actors": [
                    {
                        "actor_id": 106,
                        "name": "Cillian Murphy",
                        "role": "J. Robert Oppenheimer"
                    },
                    {
                        "actor_id": 108,
                        "name": "Emily Blunt",
                        "role": "Kitty Oppenheimer"
                    }
                ]
            },
            {
                "id": 6,
                "title": "The Dark Knight Rises",
                "year": 2012,
                "genre": [
                    "Action",
                    "Drama"
                ],
                "actors": [
                    {
                        "actor_id": 109,
                        "name": "Christian Bale",
                        "role": "Bruce Wayne / Batman"
                    },
                    {
                        "actor_id": 110,
                        "name": "Anne Hathaway",
                        "role": "Selina Kyle / Catwoman"
                    },
                    {
                        "actor_id": 106,
                        "name": "Cillian Murphy",
                        "role": "Dr. Jonathan Crane / Scarecrow"
                    }
                ]
            },
            {
                "id": 7,
                "title": "Interstellar",
                "year": 2014,
                "genre": [
                    "Adventure",
                    "Drama",
                    "Sci-Fi"
                ],
                "actors": [
                    {
                        "actor_id": 111,
                        "name": "Matthew McConaughey",
                        "role": "Cooper"
                    },
                    {
                        "actor_id": 110,
                        "name": "Anne Hathaway",
                        "role": "Brand"
                    },
                    {
                        "actor_id": 112,
                        "name": "Matt Damon",
                        "role": "Mann"
                    }
                ]
            },
            {
                "id": 8,
                "title": "Saving Private Ryan",
                "year": 1998,
                "genre": [
                    "Drama",
                    "War"
                ],
                "actors": [
                    {
                        "actor_id": 113,
                        "name": "Tom Hanks",
                        "role": "Captain Miller"
                    },
                    {
                        "actor_id": 112,
                        "name": "Matt Damon",
                        "role": "Private Ryan"
                    }
                ]
            },
            {
                "id": 9,
                "title": "Forrest Gump",
                "year": 1994,
                "genre": [
                    "Drama",
                    "Romance"
                ],
                "actors": [
                    {
                        "actor_id": 113,
                        "name": "Tom Hanks",
                        "role": "Forrest Gump"
                    },
                    {
                        "actor_id": 114,
                        "name": "Robin Wright",
                        "role": "Jenny Curran"
                    }
                ]
            },
            {
                "id": 10,
                "title": "Pulp Fiction",
                "year": 1994,
                "genre": [
                    "Crime",
                    "Drama"
                ],
                "actors": [
                    {
                        "actor_id": 115,
                        "name": "John Travolta",
                        "role": "Vincent Vega"
                    },
                    {
                        "actor_id": 116,
                        "name": "Samuel L. Jackson",
                        "role": "Jules Winnfield"
                    }
                ]
            }
        ]
        """;
}
