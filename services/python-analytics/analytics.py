"""Forecasting and anomaly detection for the SUDARASHAN-MES analytics service.

Only the standard library is used, so the service starts anywhere Python 3.10 or newer runs.
The methods match the built-in methods of the .NET host (MES.Analytics.TimeSeriesMath):
Holt's linear trend method and the modified z-score. When a season length is given and the series holds at least two
seasons, additive Holt-Winters is used instead, which the built-in method cannot do.
"""

from __future__ import annotations

import math
from statistics import median
from typing import Sequence

INTERVAL_FACTOR = 1.96
NORMAL_CONSISTENCY_FACTOR = 0.6745
DEFAULT_THRESHOLD = 3.5
MAXIMUM_VALUES = 5000
MAXIMUM_HORIZON = 366

HOLT_GRID = [0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9]
SEASONAL_GRID = [0.1, 0.3, 0.5, 0.7, 0.9]


class InputError(ValueError):
    """The request is not valid (the HTTP layer answers 400)."""


def check_values(values: object, minimum: int = 3) -> list[float]:
    if not isinstance(values, list):
        raise InputError("'values' must be a list of numbers.")
    if len(values) < minimum:
        raise InputError(f"At least {minimum} values are needed.")
    if len(values) > MAXIMUM_VALUES:
        raise InputError(f"At most {MAXIMUM_VALUES} values are allowed.")
    numbers: list[float] = []
    for value in values:
        if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value):
            raise InputError("Every value must be a finite number.")
        numbers.append(float(value))
    return numbers


def _holt_error(values: Sequence[float], alpha: float, beta: float) -> tuple[float, float, float]:
    level = values[0]
    trend = values[1] - values[0]
    squared_error = 0.0
    for index in range(1, len(values)):
        predicted = level + trend
        error = values[index] - predicted
        squared_error += error * error
        previous_level = level
        level = alpha * values[index] + (1 - alpha) * (level + trend)
        trend = beta * (level - previous_level) + (1 - beta) * trend
    return squared_error, level, trend


def holt_forecast(values: Sequence[float], horizon: int) -> dict:
    best = None
    for alpha in HOLT_GRID:
        for beta in HOLT_GRID:
            error, level, trend = _holt_error(values, alpha, beta)
            if best is None or error < best[0]:
                best = (error, level, trend, alpha, beta)
    error, level, trend, alpha, beta = best
    residual_sd = math.sqrt(error / max(1, len(values) - 2))
    forecast, lower, upper = [], [], []
    for step in range(1, horizon + 1):
        predicted = level + step * trend
        spread = INTERVAL_FACTOR * residual_sd * math.sqrt(step)
        forecast.append(round(predicted, 4))
        lower.append(round(predicted - spread, 4))
        upper.append(round(predicted + spread, 4))
    return {"forecast": forecast, "lower": lower, "upper": upper, "method": "holt-linear"}


def _holt_winters_pass(values: Sequence[float], season: int, alpha: float, beta: float, gamma: float):
    first_season = values[:season]
    second_season = values[season : 2 * season]
    level = sum(first_season) / season
    trend = (sum(second_season) / season - level) / season
    seasonals = [value - level for value in first_season]
    squared_error = 0.0
    counted = 0
    for index in range(season, len(values)):
        seasonal = seasonals[index % season]
        predicted = level + trend + seasonal
        error = values[index] - predicted
        squared_error += error * error
        counted += 1
        previous_level = level
        level = alpha * (values[index] - seasonal) + (1 - alpha) * (level + trend)
        trend = beta * (level - previous_level) + (1 - beta) * trend
        seasonals[index % season] = gamma * (values[index] - level) + (1 - gamma) * seasonal
    return squared_error, counted, level, trend, seasonals


def holt_winters_forecast(values: Sequence[float], horizon: int, season: int) -> dict:
    best = None
    for alpha in SEASONAL_GRID:
        for beta in SEASONAL_GRID:
            for gamma in SEASONAL_GRID:
                error, counted, level, trend, seasonals = _holt_winters_pass(values, season, alpha, beta, gamma)
                if best is None or error < best[0]:
                    best = (error, counted, level, trend, seasonals)
    error, counted, level, trend, seasonals = best
    residual_sd = math.sqrt(error / max(1, counted - 1))
    forecast, lower, upper = [], [], []
    for step in range(1, horizon + 1):
        seasonal = seasonals[(len(values) + step - 1) % season]
        predicted = level + step * trend + seasonal
        spread = INTERVAL_FACTOR * residual_sd * math.sqrt(step)
        forecast.append(round(predicted, 4))
        lower.append(round(predicted - spread, 4))
        upper.append(round(predicted + spread, 4))
    return {"forecast": forecast, "lower": lower, "upper": upper, "method": f"holt-winters-additive-{season}"}


def forecast(values: object, horizon: object, season_length: object = 0) -> dict:
    numbers = check_values(values, 3)
    if not isinstance(horizon, int) or isinstance(horizon, bool) or not 1 <= horizon <= MAXIMUM_HORIZON:
        raise InputError(f"'horizon' must be a whole number from 1 to {MAXIMUM_HORIZON}.")
    if not isinstance(season_length, int) or isinstance(season_length, bool) or season_length < 0:
        raise InputError("'seasonLength' must be a whole number, 0 or more.")
    if season_length >= 2 and len(numbers) >= 2 * season_length:
        return holt_winters_forecast(numbers, horizon, season_length)
    return holt_forecast(numbers, horizon)


def anomalies(values: object, threshold: object = DEFAULT_THRESHOLD) -> dict:
    numbers = check_values(values, 3)
    if isinstance(threshold, bool) or not isinstance(threshold, (int, float)) or not threshold > 0:
        raise InputError("'threshold' must be a number above 0.")
    middle = median(numbers)
    mad = median([abs(value - middle) for value in numbers])
    scores: list[float] = []
    indexes: list[int] = []
    for index, value in enumerate(numbers):
        if mad > 0:
            score = round(NORMAL_CONSISTENCY_FACTOR * (value - middle) / mad, 3)
        elif value == middle:
            score = 0.0
        else:
            score = 999.0 if value > middle else -999.0
        scores.append(score)
        if abs(score) > threshold:
            indexes.append(index)
    return {"indexes": indexes, "scores": scores, "threshold": float(threshold), "method": "modified-z-score"}
