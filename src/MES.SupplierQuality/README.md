# MES.SupplierQuality

Supplier corrective action requests (SCAR: request with due date, supplier response with root cause and action, review and close with effectiveness) and the supplier scorecard built from the existing incoming inspections and nonconformances.

Scorecard for a period: decided inspection lots (accepted, accepted with deviation, rejected), lot acceptance rate, nonconformances, open and overdue SCARs, score and rating A to D. Score = acceptance rate (a deviation counts half) minus 5 points per overdue SCAR; A from 95, B from 85, C from 70, else D.

API: `/api/v1/supplier-quality/...`. Permissions: `supplierquality.read`, `supplierquality.manage`.
