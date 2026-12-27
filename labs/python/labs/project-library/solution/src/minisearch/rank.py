"""BM25: rare words and short documents count more."""

import math

K, B = 1.2, 0.75


def bm25(frequency: int, length: int, average: float, documents: int, containing: int) -> float:
    idf = math.log(1 + (documents - containing + 0.5) / (containing + 0.5))
    return idf * frequency * (K + 1) / (frequency + K * (1 - B + B * length / average))
