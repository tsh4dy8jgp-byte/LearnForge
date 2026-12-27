"""Ways through networks, and tables of small results."""

import heapq
from bisect import bisect_right
from collections import deque


class CycleError(ValueError):
    """The rules form a circle. .cycle holds its names, for example ["a", "b"]: a needs b, b needs a."""

    def __init__(self, cycle):
        super().__init__(" -> ".join([*cycle, cycle[0]]))
        self.cycle = cycle


def neighbours(grid, row, column):
    """Yield the positions next to a cell that lie inside the grid."""
    for r, c in ((row - 1, column), (row + 1, column), (row, column - 1), (row, column + 1)):
        if 0 <= r < len(grid) and 0 <= c < len(grid[r]):
            yield r, c


def islands(grid):
    """Count the connected areas of # in a list of texts."""
    # lab:begin For each # that you have not seen yet: count it, and mark everything connected with it.
    seen, count = set(), 0
    for row, line in enumerate(grid):
        for column, sign in enumerate(line):
            if sign == "#" and (row, column) not in seen:
                count += 1
                seen.add((row, column))
                stack = [(row, column)]
                while stack:
                    for cell in neighbours(grid, *stack.pop()):
                        if grid[cell[0]][cell[1]] == "#" and cell not in seen:
                            seen.add(cell)
                            stack.append(cell)
    return count
    # lab:end


def fewest_moves(maze):
    """The fewest moves from S to E. # is a wall. Return None if there is no way."""
    # lab:begin
    start = next((r, line.index("S")) for r, line in enumerate(maze) if "S" in line)
    moves, queue = {start: 0}, deque([start])
    while queue:
        cell = queue.popleft()
        if maze[cell[0]][cell[1]] == "E":
            return moves[cell]
        for step in neighbours(maze, *cell):
            if maze[step[0]][step[1]] != "#" and step not in moves:
                moves[step] = moves[cell] + 1
                queue.append(step)
    return None
    # lab:end


def route(roads, start, goal):
    """Return (cost, [stops]) of the cheapest way, or None. roads: {"A": {"B": 4}}. A stop without roads may be missing."""
    # lab:begin Put (cost, stop, previous stop) into the heap.
    came_from, heap = {}, [(0, start, None)]
    while heap:
        cost, stop, previous = heapq.heappop(heap)
        if stop in came_from:
            continue
        came_from[stop] = previous
        if stop == goal:
            way = []
            while stop is not None:
                way.append(stop)
                stop = came_from[stop]
            return cost, way[::-1]
        for following, extra in roads.get(stop, {}).items():
            if following not in came_from:
                heapq.heappush(heap, (cost + extra, following, stop))
    return None
    # lab:end


def build_order(needs):
    """needs: {"app": {"lib"}, ...}. Return all tasks, each after everything it needs.

    When several tasks are possible, take the first in the alphabet. Raise CycleError for a circle.
    """
    # lab:begin Count open requirements. A heap holds the tasks that are ready. What is left at the end contains a circle.
    tasks = set(needs).union(*needs.values())
    waiting = {task: set(needs.get(task, ())) for task in tasks}
    needed_by = {task: [t for t in tasks if task in waiting[t]] for task in tasks}
    ready = [task for task in tasks if not waiting[task]]
    heapq.heapify(ready)
    order = []
    while ready:
        task = heapq.heappop(ready)
        order.append(task)
        for other in needed_by[task]:
            waiting[other].discard(task)
            if not waiting[other]:
                heapq.heappush(ready, other)
    if len(order) < len(tasks):
        way = [min(task for task in tasks if waiting[task])]
        while (following := min(waiting[way[-1]])) not in way:
            way.append(following)
        raise CycleError(way[way.index(following):])
    return order
    # lab:end


def edit_distance(a, b):
    """The fewest letters to insert, delete or replace to turn a into b."""
    # lab:begin One row of the table is enough: distances from the letters of a so far to every start of b.
    row = list(range(len(b) + 1))
    for i, letter in enumerate(a, start=1):
        before, row[0] = row[0], i
        for j, other in enumerate(b, start=1):
            before, row[j] = row[j], min(row[j] + 1, row[j - 1] + 1, before + (letter != other))
    return row[-1]
    # lab:end


def longest_common(a, b):
    """The longest list of items that occur in both lists in the same order. Any one of the longest is fine."""
    # lab:begin length[i][j] is the length for a[i:] and b[j:]. Fill it from the end, then walk from the start.
    length = [[0] * (len(b) + 1) for _ in range(len(a) + 1)]
    for i in range(len(a) - 1, -1, -1):
        for j in range(len(b) - 1, -1, -1):
            length[i][j] = length[i + 1][j + 1] + 1 if a[i] == b[j] else max(length[i + 1][j], length[i][j + 1])
    result, i, j = [], 0, 0
    while i < len(a) and j < len(b):
        if a[i] == b[j]:
            result.append(a[i])
            i, j = i + 1, j + 1
        elif length[i + 1][j] >= length[i][j + 1]:
            i += 1
        else:
            j += 1
    return result
    # lab:end


def best_plan(jobs):
    """jobs: (start, end, pay). Return the highest total pay of jobs that do not overlap.

    A job may start at the moment another one ends. There can be 100,000 jobs.
    """
    # lab:begin best[i] is the highest pay with the first i jobs, sorted by end. The last job is taken or not.
    jobs = sorted(jobs, key=lambda job: job[1])
    ends, best = [job[1] for job in jobs], [0]
    for i, (start, _, pay) in enumerate(jobs):
        best.append(max(best[i], best[bisect_right(ends, start, 0, i)] + pay))
    return best[-1]
    # lab:end
