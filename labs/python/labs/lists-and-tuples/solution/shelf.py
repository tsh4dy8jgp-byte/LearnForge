"""Work with a list of books. A book is (title, author, year, pages)."""


def titles(books):
    """Return only the titles, in the same order."""
    # lab:begin A loop with append, or a comprehension.
    return [title for title, _, _, _ in books]
    # lab:end


def newest(books, count):
    """Return the newest books first. Equal years are ordered by title. Do not change books."""
    # lab:begin Use sorted with a key that is a tuple, then a slice.
    return sorted(books, key=lambda book: (-book[2], book[0]))[:count]
    # lab:end


def without(books, title):
    """Return a new list without the book of that title."""
    # lab:begin Keep the others.
    return [book for book in books if book[0] != title]
    # lab:end


def running_pages(books):
    """Return the total number of pages after each book, such as [200, 500, 650]."""
    # lab:begin Combine an accumulator with a list that grows.
    result, total = [], 0
    for book in books:
        total += book[3]
        result.append(total)
    return result
    # lab:end


def chunks(values, size):
    """Split a list into parts of the given size. The last part may be shorter."""
    # lab:begin range with a step gives you the start of every part.
    return [values[start:start + size] for start in range(0, len(values), size)]
    # lab:end


def transpose(rows):
    """Turn rows into columns: [[1, 2], [3, 4], [5, 6]] gives [[1, 3, 5], [2, 4, 6]]."""
    # lab:begin Two loops, or zip(*rows). Return lists, not tuples.
    return [list(column) for column in zip(*rows)]
    # lab:end


def merge_sorted(left, right):
    """Merge two sorted lists into one sorted list without sort or sorted."""
    # lab:begin Compare the first unused item of both lists. At the end, add what is left over.
    result, i, j = [], 0, 0
    while i < len(left) and j < len(right):
        if left[i] <= right[j]:
            result.append(left[i])
            i += 1
        else:
            result.append(right[j])
            j += 1
    return result + left[i:] + right[j:]
    # lab:end
