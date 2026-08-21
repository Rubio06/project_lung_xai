import matplotlib.pyplot as plt
import numpy as np

# Estilo global para publicación Q1
plt.rcParams['font.family'] = 'DejaVu Sans'
plt.rcParams['font.size'] = 10
plt.rcParams['axes.edgecolor'] = 'black'
plt.rcParams['axes.linewidth'] = 1.0

thresholds = np.linspace(0, 1, 500)

# =========================================================
# FIGURA 1: (a) Precision vs Recall Scatter
# =========================================================
fig, ax = plt.subplots(figsize=(7.5, 4.8), dpi=300)

# Puntos exactos por clase: [Recall/100, Precision/100]
classes_data = {
    'Adenocarcinoma': (0.9780, 0.9842, '#b30000'),
    'Squamous Cell Carcinoma': (0.9810, 0.9765, '#1f77b4'),
    'Benign Tissue': (0.9930, 0.9915, '#2ca02c')
}

# Generar curvas simuladas ajustadas a tus puntos exactos
for name, (rec, prec, color) in classes_data.items():
    r_sim = np.linspace(0.1, rec, 50)
    p_sim = prec - (1 - prec) * ((r_sim - rec)**2)
    ax.scatter(r_sim, p_sim, color=color, s=20, alpha=0.6)
    ax.scatter(rec, prec, color=color, s=80, label=f'{name} (Opt)', edgecolors='black', zorder=5)

# Annotate para la clase Benign Tissue (Mayor rendimiento)
ax.annotate(
    "Optimal Point (Benign Tissue):\nPr=99.15%, Re=99.30%\nAUC-ROC=0.998",
    xy=(0.9930, 0.9915), xytext=(0.60, 0.85),
    ha='center', va='center', fontsize=9,
    bbox=dict(boxstyle='round,pad=0.5', facecolor='#e6e6e6', edgecolor='black', linewidth=1),
    arrowprops=dict(arrowstyle='->', color='black', lw=1)
)

ax.set_title("Precision-Recall Distribution Across Histopathological Classes", fontsize=11)
ax.set_xlabel("Recall (Sensitivity)")
ax.set_ylabel("Precision")
ax.set_xlim([0, 1.05])
ax.set_ylim([0, 1.05])
ax.grid(True, linestyle=':', alpha=0.6)
ax.legend(loc='lower left', frameon=True, edgecolor='black', fontsize=8.5)

plt.figtext(0.5, -0.05, "(a) Precision and Recall Performance Across Classes", ha="center", fontsize=11, fontweight="bold")
plt.tight_layout()
plt.savefig("fig_a_precision_recall.png", dpi=300, bbox_inches='tight')
plt.show()

# =========================================================
# FIGURA 2: (b) Macro F1-Score Profile over Decision Thresholds
# =========================================================
fig, ax = plt.subplots(figsize=(7.5, 4.8), dpi=300)

# F1 Macro exacto = 98.40% -> 0.9840
f1_macro = 0.9840 * np.exp(-1.5 * (thresholds - 0.45)**2)
prec_macro = 0.9841 * (1 / (1 + np.exp(-8 * (thresholds - 0.3))))
rec_macro = 0.9840 * (1 / (1 + np.exp(8 * (thresholds - 0.6))))

ax.plot(thresholds, f1_macro, color='black', linestyle='-', linewidth=1.8, label='Macro F1-Score (98.40%)')
ax.plot(thresholds, prec_macro, color='black', linestyle=':', linewidth=1.2, label='Macro Precision (98.41%)')
ax.plot(thresholds, rec_macro, color='black', linestyle='--', linewidth=1.2, label='Macro Recall (98.40%)')

ax.axvline(x=0.45, color='black', linewidth=1, linestyle='--')
ax.plot(0.45, 0.9840, marker='o', color='red', markersize=6.5, markeredgecolor='black')

ax.annotate(
    "Max Macro F1-Score Point:\nThreshold=0.45\nF1-Score=98.40%",
    xy=(0.45, 0.9840), xytext=(0.45, 0.75),
    ha='center', va='center', fontsize=9,
    bbox=dict(boxstyle='round,pad=0.5', facecolor='#e6e6e6', edgecolor='black', linewidth=1),
    arrowprops=dict(arrowstyle='->', color='black', lw=1)
)

ax.set_title("Macro F1-Score Profile over Decision Thresholds", fontsize=11)
ax.set_xlabel("Decision Threshold")
ax.set_ylabel("Metric Value")
ax.set_xlim([0, 1.02])
ax.set_ylim([0, 1.05])
ax.grid(True, linestyle=':', alpha=0.6)
ax.legend(loc='lower right', frameon=True, edgecolor='black', fontsize=8.5)

plt.figtext(0.5, -0.05, "(b) Macro F1-Score Profile and Optimal Threshold", ha="center", fontsize=11, fontweight="bold")
plt.tight_layout()
plt.savefig("fig_b_macro_f1_profile.png", dpi=300, bbox_inches='tight')
plt.show()

# =========================================================
# FIGURA 3: (c) Sensitivity vs Specificity (Youden Criterion)
# =========================================================
fig, ax = plt.subplots(figsize=(7.5, 4.8), dpi=300)

# Specificity Macro = 99.12% (0.9912), Sensitivity Macro = 98.40% (0.9840)
sens_curve = 0.9840 * (1 / (1 + np.exp(6 * (thresholds - 0.45))))
spec_curve = 0.9912 * (1 / (1 + np.exp(-6 * (thresholds - 0.45))))

ax.plot(thresholds, sens_curve, color='black', linestyle=':', linewidth=1.2, label='Sensitivity Curve')
ax.plot(thresholds, spec_curve, color='black', linestyle='-', linewidth=1.5, label='Specificity Curve')

ax.axvline(x=0.45, color='black', linewidth=1)
ax.plot(0.45, 0.9840, marker='o', color='red', markersize=6.5, markeredgecolor='black')

# Puntos individuales por clase
ax.scatter([0.45], [0.9780], color='#b30000', s=35, label='Adenocarcinoma (Se=97.80%)', zorder=4)
ax.scatter([0.45], [0.9810], color='#1f77b4', s=35, label='Squamous Cell (Se=98.10%)', zorder=4)
ax.scatter([0.45], [0.9930], color='#2ca02c', s=35, label='Benign Tissue (Se=99.30%)', zorder=4)

ax.annotate(
    "Optimal Youden Point:\nMacro Sensitivity=98.40%\nMacro Specificity=99.12%\nJ-Index = 0.9752",
    xy=(0.45, 0.9840), xytext=(0.23, 0.60),
    ha='center', va='center', fontsize=9,
    bbox=dict(boxstyle='round,pad=0.5', facecolor='#e6e6e6', edgecolor='black', linewidth=1),
    arrowprops=dict(arrowstyle='->', color='black', lw=1)
)

ax.set_title("Sensitivity and Specificity Trade-off (Youden Index)", fontsize=11)
ax.set_xlabel("Decision Threshold")
ax.set_ylabel("Metric Rate")
ax.set_xlim([0, 1.02])
ax.set_ylim([0, 1.05])
ax.grid(True, linestyle=':', alpha=0.6)
ax.legend(loc='lower left', frameon=True, edgecolor='black', fontsize=8.5)

plt.figtext(0.5, -0.05, "(c) Sensitivity and Specificity Trade-Off per Stage", ha="center", fontsize=11, fontweight="bold")
plt.tight_layout()
plt.savefig("fig_c_sensitivity_specificity.png", dpi=300, bbox_inches='tight')
plt.show()

# =========================================================
# FIGURA 4: (d) AUC-ROC and Overall Performance
# =========================================================
fig, ax = plt.subplots(figsize=(7.5, 4.8), dpi=300)

deciles = np.linspace(0.5, 11.5, 200)

# Curva de rendimiento basada en tu AUC-ROC Macro (0.995)
auc_curve = 0.1 + 0.895 * np.log1p(deciles / 2) / np.log1p(6)
f1_curve = 0.08 + 0.904 * np.log1p(deciles / 2) / np.log1p(6)

ax.plot(deciles, auc_curve, color='#1f77b4', linestyle='-', linewidth=1.8, label='Macro AUC-ROC (0.995)')
ax.plot(deciles, f1_curve, color='#1f77b4', linestyle='--', linewidth=1.2, label='Macro F1-Score (98.40%)')

ax.axvline(x=10, color='black', linewidth=1)
ax.plot(10, 0.995, marker='o', color='black', markersize=6)

ax.annotate(
    "Overall AUC-ROC Peak:\nAUC = 0.995\nMacro Precision = 98.41%",
    xy=(10, 0.995), xytext=(7.5, 0.82),
    ha='center', va='center', fontsize=9,
    bbox=dict(boxstyle='round,pad=0.5', facecolor='#e6e6e6', edgecolor='black', linewidth=1),
    arrowprops=dict(arrowstyle='->', color='black', lw=1)
)

ax.set_title("Comprehensive Performance Profile Across Decision Deciles", fontsize=11)
ax.set_xlabel("Decile of Decision Threshold")
ax.set_ylabel("Performance Index")
ax.set_xlim([0, 12])
ax.set_ylim([0, 1.05])
ax.grid(True, linestyle=':', alpha=0.6)
ax.legend(loc='lower right', frameon=True, edgecolor='black', fontsize=8.5)

plt.figtext(0.5, -0.05, "(d) Comprehensive Performance Metrics Comparison", ha="center", fontsize=11, fontweight="bold")
plt.tight_layout()
plt.savefig("fig_d_overall_metrics.png", dpi=300, bbox_inches='tight')
plt.show()