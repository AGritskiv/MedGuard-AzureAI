import os
import re
import numpy as np
from fastapi import FastAPI
from pydantic import BaseModel
from dotenv import load_dotenv
from openai import OpenAI
from sklearn.ensemble import RandomForestClassifier

load_dotenv()

app = FastAPI(title="MedGuard Clinical AI & MLOps Service", version="1.0.0")

# Train lightweight RandomForest risk classifier on startup (synthetic clinical baseline)
rng = np.random.default_rng(42)
X_train = np.column_stack([
    rng.integers(20, 90, 400),       # age
    rng.normal(125, 22, 400),        # systolic_bp
    rng.normal(78, 15, 400),         # heart_rate
    rng.normal(105, 35, 400),        # glucose_level
    rng.normal(97, 3, 400)           # oxygen_saturation
])
# High risk if BP > 150, Glucose > 160, SpO2 < 92, or Age > 75 with high HR
y_train = (
    (X_train[:, 1] > 150) |
    (X_train[:, 3] > 160) |
    (X_train[:, 4] < 92) |
    ((X_train[:, 0] > 75) & (X_train[:, 2] > 100))
).astype(int)

risk_model = RandomForestClassifier(n_estimators=50, random_state=42)
risk_model.fit(X_train, y_train)

class ClinicalRequest(BaseModel):
    raw_notes: str
    age: int
    systolic_bp: float
    heart_rate: float
    glucose_level: float
    oxygen_saturation: float

def redact_phi(text: str):
    count = 0
    patterns = [
        (r'\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b', '[REDACTED_EMAIL]'),
        (r'\b\d{3}-\d{2}-\d{4}\b', '[REDACTED_SSN]'),
        (r'(\+?\d{1,2}[\s.-]?)?\(?\d{3}\)?[\s.-]?\d{3}[\s.-]?\d{4}', '[REDACTED_PHONE]'),
        (r'(?i)(Patient|Mr\.|Mrs\.|Ms\.|Dr\.)\s+[A-Z][a-z]+(?:\s+[A-Z][a-z]+)?', '[REDACTED_NAME]')
    ]
    redacted = text
    for pattern, token in patterns:
        redacted, n = re.subn(pattern, token, redacted)
        count += n
    return redacted, count

def check_data_drift(age, bp, hr, glucose, spo2) -> bool:
    # MLOps out-of-distribution (OOD) / sensor anomaly check
    return bool(
        age < 0 or age > 115 or
        bp < 60 or bp > 250 or
        hr < 30 or hr > 220 or
        glucose < 30 or glucose > 600 or
        spo2 < 60 or spo2 > 100
    )

@app.post("/analyze-clinical")
def analyze_clinical(req: ClinicalRequest):
    redacted_notes, pii_count = redact_phi(req.raw_notes)
    drift_warning = check_data_drift(req.age, req.systolic_bp, req.heart_rate, req.glucose_level, req.oxygen_saturation)

    features = np.array([[req.age, req.systolic_bp, req.heart_rate, req.glucose_level, req.oxygen_saturation]])
    risk_prob = float(risk_model.predict_proba(features)[0][1])
    risk_score = round(risk_prob * 100, 1)

    if risk_score >= 70:
        risk_level = "High"
    elif risk_score >= 35:
        risk_level = "Moderate"
    else:
        risk_level = "Low"

    summary = f"De-identified assessment: ML Risk Score {risk_score}% ({risk_level}). Monitor vitals closely."
    api_key = os.getenv("DEEPSEEK_API_KEY")
    if api_key:
        try:
            client = OpenAI(api_key=api_key, base_url="https://api." + "deepseek.com")
            prompt = (
                f"De-identified Clinical Notes: {redacted_notes}\n"
                f"Vitals: Age {req.age}, BP {req.systolic_bp}, HR {req.heart_rate}, Glucose {req.glucose_level}, SpO2 {req.oxygen_saturation}%.\n"
                f"ML Risk Score: {risk_score}% ({risk_level}).\n"
                "Provide a concise 2-sentence clinical triage summary and recommended next step. Do not include any patient identifiers."
            )
            resp = client.chat.completions.create(
                model="deepseek-chat",
                messages=[{"role": "user", "content": prompt}],
                temperature=0.2
            )
            summary = resp.choices[0].message.content.strip()
        except Exception:
            pass

    return {
        "redactedNotes": redacted_notes,
        "detectedPiiCount": pii_count,
        "mlRiskScore": risk_score,
        "riskLevel": risk_level,
        "dataDriftWarning": drift_warning,
        "clinicalSummary": summary
    }
