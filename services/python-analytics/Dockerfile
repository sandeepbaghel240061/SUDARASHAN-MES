FROM python:3.12-slim
WORKDIR /app
COPY analytics.py app.py ./
RUN useradd --system --no-create-home analytics
USER analytics
ENV ANALYTICS_HOST=0.0.0.0 ANALYTICS_PORT=5200
EXPOSE 5200
HEALTHCHECK CMD python -c "import urllib.request;urllib.request.urlopen('http://127.0.0.1:5200/health')"
CMD ["python", "app.py"]
