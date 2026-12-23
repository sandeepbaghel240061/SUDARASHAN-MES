# MES analytics service (Python)

Optional microservice for forecasting and anomaly detection. The MES works without it (the built-in .NET methods give
the same answers for the same data), but the service adds a seasonal forecast (additive Holt-Winters, for example a
weekly pattern in daily data) and is the place to add real machine-learning models later.

Standard library only, Python 3.10 or newer.

| Call | Body | Answer |
|---|---|---|
| `GET /health` | none | `{"status":"ok","version":"1.0.0"}` |
| `POST /v1/forecast` | `{"values":[...],"horizon":7,"seasonLength":7}` | `forecast`, `lower`, `upper`, `method` |
| `POST /v1/anomalies` | `{"values":[...],"threshold":3.5}` | `indexes`, `scores`, `threshold`, `method` |

## Run

```bash
ANALYTICS_API_KEY=change-me python app.py        # listens on 127.0.0.1:5200
python -m unittest discover -s tests -v           # tests
docker compose up analytics                       # from the repository root
```

## Connect it to the MES

In the API (and the portal) configuration, `Analytics:PythonService`:

```json
{ "Enabled": true, "BaseUrl": "http://localhost:5200", "ApiKey": "<same value as ANALYTICS_API_KEY>", "TimeoutSeconds": 15 }
```

Keep the key in user secrets or an environment variable (`Analytics__PythonService__ApiKey`). The address is only set in the
host configuration, never by users or process designs. With `Enabled` false the MES uses the built-in methods; the
process activity "Python service" then fails with a clear message.

## Security notes

* Without `ANALYTICS_API_KEY` the service refuses nothing; only run it that way on 127.0.0.1.
* Request bodies are limited to 1 MB and 5000 values. Nothing is stored or logged except the request line.
* The service has no access to the MES database; the MES sends only the numbers.
