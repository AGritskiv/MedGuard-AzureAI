# MedGuard AzureAI — Clinical Triage, PHI De-identification & MLOps Platform

A healthcare-focused microservices platform built with **.NET 8 (Clean Architecture)** and **Python (FastAPI + Scikit-Learn + LLM)**. Designed around HIPAA/GDPR data privacy principles, clinical machine learning risk scoring, MLOps data drift detection, and immutable compliance audit logging.

## Key Features

- **Automated PHI/PII De-identification:** Regex & NLP sanitization redacting patient names, SSNs, phone numbers, and emails prior to persistence or cloud LLM inference.
- **ML Clinical Risk Scoring (Scikit-Learn):** Random Forest classifier evaluating patient vitals (Age, Systolic BP, Heart Rate, Glucose, SpO2) with probability risk stratification (`Low`, `Moderate`, `High`).
- **MLOps Out-of-Distribution (Data Drift) Monitoring:** Real-time anomaly detection flagging sensor/input drift outside clinical training bounds.
- **HIPAA Compliance Audit Trail & RBAC:** Role-based access control (`Doctor`, `Auditor`) backed by PostgreSQL audit logs.

## Quick Start

1. Copy `MedGuard.AI/.env.example` to `MedGuard.AI/.env` and add your `DEEPSEEK_API_KEY`.
2. Start all services using Docker Compose:
   ```bash
   docker compose up --build -d
   ```
3. Open `http://localhost:5123` to register as `Doctor` or `Auditor`.
