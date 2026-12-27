"""Small calculations before a load test."""

import math


def threads_needed(requests_per_second, seconds, load=0.7):
    """Threads for this traffic if they should be busy at most for the share load. Little's law."""
    # lab:begin
    return math.ceil(requests_per_second * seconds / load)
    # lab:end


def connections(copies, workers, pool_size, max_overflow, others=0):
    """The largest number of database connections: the pools of all workers, and others such as a worker for jobs."""
    # lab:begin
    return copies * workers * (pool_size + max_overflow) + others
    # lab:end


def copies_allowed(limit, workers, pool_size, max_overflow, reserve=10):
    """How many copies fit under the limit of the database if some connections stay free? During an update there is one more copy."""
    # lab:begin
    return max(0, (limit - reserve) // (workers * (pool_size + max_overflow)) - 1)
    # lab:end
