namespace YAP;

public static class FzyMatcher
{
    // my litmus test on whether these are
    // good params or not is whether "vt" returns "valuetag"
    // and everything else Feels Right
    const float SCORE_CONSEC = 0.7f;
    const float SCORE_UPPER = 0.7f;
    const float SCORE_GAP_LEADING = -0.2f;
    const float SCORE_GAP_INNER = -0.05f;
    const float SCORE_GAP_TRAILING = -0.05f;
    const float MAX_SCORE = float.PositiveInfinity;
    const float MIN_SCORE = float.NegativeInfinity;

    // for our domain, it's protoflux/components.
    // 64 is a reasonable upper limit on protoflux/component names
    const int MAX_LEN = 64;
    static float[] BEST_MATCH = new float[MAX_LEN];
    static float[] BEST = new float[MAX_LEN];

    // assumes initneedle already called
    public static bool HasMatch(ReadOnlySpan<char> haystack, ReadOnlySpan<char> needle)
    {
        if (haystack.Length < needle.Length)
        {
            return false;
        }

        ReadOnlySpan<char> slice = haystack;
        for (int i = 0; i < needle.Length; i++)
        {
            int si = slice.IndexOf(needle[i]);
            if (si == -1)
            {
                return false;
            }

            slice = slice.Slice(si + 1);
        }

        return true;
    }

    // only called if has_match is true. variants precomputed for speed.
    // preconditions:
    // - length of haystack and needle are both > 0
    // - length of haystack <= 64
    public static float Score(ReadOnlySpan<char> haystack, ReadOnlySpan<char> haystack_lower,
                              ReadOnlySpan<char> needle, ReadOnlySpan<char> needle_lower)
    {
        // can only be true if both strings are equal
        if (haystack.Length == needle.Length)
        {
            return MAX_SCORE;
        }

        // previous best match, previous best, running score
        float prev_bm = MIN_SCORE;
        float prev_b = MIN_SCORE;
        float prev_score = MIN_SCORE;

        // fzy
        for (int i = 0; i < needle.Length; i++)
        {
            float gap_score = (i == needle.Length - 1) ? SCORE_GAP_TRAILING : SCORE_GAP_INNER;
            for (int j = 0; j < haystack.Length; j++)
            {
                if (needle_lower[i] == haystack_lower[j])
                {
                    float score = MIN_SCORE;
                    float upperbonus = char.IsUpper(haystack[j]) ? SCORE_UPPER : 0;
                    if (i == 0)
                    {
                        score = (j * SCORE_GAP_LEADING) + upperbonus;
                    }
                    else if (j > 0)
                    {
                        score = Math.Max(prev_b + upperbonus, prev_bm + SCORE_CONSEC);
                    }

                    prev_bm = BEST_MATCH[j];
                    prev_b = BEST[j];
                    BEST_MATCH[j] = score;
                    prev_score = Math.Max(score, prev_score + gap_score);
                }
                else
                {
                    prev_bm = BEST_MATCH[j];
                    prev_b = BEST[j];
                    BEST_MATCH[j] = MIN_SCORE;
                    prev_score = prev_score + gap_score;
                }

                BEST[j] = prev_score;
            }
        }

        return BEST[haystack.Length - 1];
    }
}