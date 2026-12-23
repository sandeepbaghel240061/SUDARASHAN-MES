# MES.Analytics: analytics, AI and digital twin (Phase 10)

**Status: in development, not production-ready.**

* `AnalyticsService`: KPIs, daily series (`orders-completed`, `scrap-quantity`, `nonconformances`, `downtime-minutes`,
  `breakdowns`, `andon-calls`), forecasts and anomaly detection. Each measure needs the read permission of its subject.
* `TimeSeriesMath`: Holt's linear trend forecast with a 95 % range, and the modified z-score (threshold 3.5). Pure code.
* `PythonServiceClient` (`IPythonServiceClient`): the optional Python service in `services/python-analytics`. Configure
  `Analytics:PythonService` (`Enabled`, `BaseUrl`, `ApiKey`, `TimeoutSeconds`) in the host. In "automatic" mode a failing
  service falls back to the built-in method; "Python" refuses when it is not configured.
* `DigitalTwinService`: live tree of plants down to machines with health (running / idle ok, setup warning, down critical,
  an unanswered Andon call critical).
* API: `/api/v1/analytics/status|metrics|kpis|series|forecast|anomalies|digital-twin`. Portal: `/analytics`, `/analytics/digital-twin`.
* Process engine: the activity **Python service** (`forecast` or `anomalies`) calls the same client.
