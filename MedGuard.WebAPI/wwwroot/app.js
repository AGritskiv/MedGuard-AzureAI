let token = localStorage.getItem('mg_token');
let userEmail = localStorage.getItem('mg_email');
let userRole = localStorage.getItem('mg_role');

function updateUI() {
    const isAuth = Boolean(token);
    document.getElementById('authView').classList.toggle('hidden', isAuth);
    document.getElementById('appView').classList.toggle('hidden', !isAuth);
    document.getElementById('userSection').classList.toggle('hidden', !isAuth);
    if (isAuth) {
        document.getElementById('userEmailDisplay').textContent = userEmail;
        document.getElementById('roleBadge').textContent = userRole;
        document.getElementById('auditTabBtn').classList.toggle('hidden', userRole !== 'Auditor');
        loadCases();
    }
}

async function handleAuth(type) {
    const email = document.getElementById('emailInput').value.trim();
    const password = document.getElementById('passwordInput').value.trim();
    const role = document.getElementById('roleSelect').value;
    const errDiv = document.getElementById('authError');
    errDiv.classList.add('hidden');

    try {
        const res = await fetch('/api/Auth/' + type, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email: email, password: password, role: role })
        });
        if (!res.ok) throw new Error(await res.text() || 'Auth failed');
        if (type === 'register') return await handleAuth('login');

        const data = await res.json();
        token = data.token;
        userEmail = data.email;
        userRole = data.role;
        localStorage.setItem('mg_token', token);
        localStorage.setItem('mg_email', userEmail);
        localStorage.setItem('mg_role', userRole);
        updateUI();
    } catch (err) {
        errDiv.textContent = err.message;
        errDiv.classList.remove('hidden');
    }
}

function logout() {
    localStorage.clear();
    token = null;
    updateUI();
}

async function analyzeCase() {
    const btn = document.getElementById('analyzeBtn');
    btn.disabled = true;
    btn.textContent = 'Running De-ID & ML Model...';

    const payload = {
patientCode: document.getElementById('patientCode').value,
rawNotes: document.getElementById('rawNotes').value,
age: Number(document.getElementById('ageInput').value),
systolicBp: Number(document.getElementById('bpInput').value),
heartRate: Number(document.getElementById('hrInput').value),
glucoseLevel: Number(document.getElementById('glucoseInput').value),
oxygenSaturation: Number(document.getElementById('spo2Input').value)
};
try {
const res = await fetch('/api/Cases/analyze', {
method: 'POST',
headers: { 'Content-Type': 'application/json', 'Authorization': 'Bearer ' + token },
body: JSON.stringify(payload)
});
if (!res.ok) throw new Error('Analysis failed');
await loadCases();
} finally {
btn.disabled = false;
btn.textContent = 'De-identify & Run ML Triage';
}
}
async function loadCases() {
const res = await fetch('/api/Cases', { headers: { 'Authorization': 'Bearer ' + token } });
if (res.status === 401) return logout();
const cases = await res.json();
const list = document.getElementById('casesList');
list.innerHTML = cases.map(function(c) {
const riskColor = c.riskLevel === 'High' ? 'text-red-400 bg-red-950' : 'text-emerald-400 bg-emerald-950';
const driftBadge = c.dataDriftWarning ? 'MLOps Drift Alert' : '';
return '' +
'' +
'' + c.patientCode + '' +
'' + driftBadge +
'PII Redacted: ' + c.detectedPiiCount + '' +
'ML Risk: ' + c.mlRiskScore + '% (' + c.riskLevel + ')' +
'' +
'' + c.redactedNotes + '' +
'' + c.clinicalSummary + '' +
'';
}).join('');
}
async function showTab(tab) {
document.getElementById('casesList').classList.toggle('hidden', tab !== 'cases');
document.getElementById('auditList').classList.toggle('hidden', tab !== 'audit');
if (tab === 'audit') {
const res = await fetch('/api/Cases/audit-logs', { headers: { 'Authorization': 'Bearer ' + token } });
const logs = await res.json();
document.getElementById('auditList').innerHTML = logs.map(function(l) {
return '' +
'[' + l.timestamp + '] ' + l.userEmail + ' (' + l.userRole + ') -> ' + l.action + ' | ' + l.details +
'';
}).join('');
}
}
updateUI();
