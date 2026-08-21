"""
Script para generar gráficos de comparación de modelos de ML
(Accuracy, Precision, Recall, F1-Score) en formato PDF vectorial,
listos para insertar en LaTeX con \\includegraphics.

IMPORTANTE: Reemplaza los valores de 'metricas' de abajo por los
resultados REALES que obtuviste al evaluar cada modelo en tu set
de test. No inventes ni ajustes valores — el gráfico debe reflejar
tus experimentos reales para que el paper sea válido y defendible.
"""

import os
import matplotlib.pyplot as plt

# =============================================================
# ESTILO GENERAL (consistente con formato IEEE)
# =============================================================
plt.rcParams.update({
    "font.size": 11,
    "font.family": "serif",
    "axes.grid": True,
    "grid.alpha": 0.3,
    "axes.axisbelow": True,
})

CARPETA_SALIDA = "images"
COLORES = ["#4C72B0", "#DD8452", "#55A868", "#C44E52", "#8172B2", "#937860"]

# =============================================================
# 1) REEMPLAZA ESTOS VALORES POR TUS RESULTADOS REALES
# =============================================================
# Cada modelo con sus 4 métricas reales (obtenidas al evaluar en
# tu set de test, como el classification_report que ya generaste)

metricas = {
    "ResNet-50":       {"accuracy": 0.9987, "precision": 0.9987, "recall": 0.9987, "f1": 0.9987},
    "VGG-16":          {"accuracy": 0.0000, "precision": 0.0000, "recall": 0.0000, "f1": 0.0000},  # <-- reemplaza
    "EfficientNet-B5": {"accuracy": 0.0000, "precision": 0.0000, "recall": 0.0000, "f1": 0.0000},  # <-- reemplaza
    # Agrega aquí tus demás modelos entrenados...
}


# =============================================================
# FUNCIÓN PARA GENERAR CADA GRÁFICO DE BARRAS
# =============================================================
def graficar_metrica(metricas: dict, nombre_metrica: str, titulo: str, nombre_archivo: str):
    modelos = list(metricas.keys())
    valores = [metricas[m][nombre_metrica] for m in modelos]

    fig, ax = plt.subplots(figsize=(5, 3.5))

    barras = ax.bar(
        modelos,
        valores,
        color=COLORES[: len(modelos)],
        edgecolor="black",
        linewidth=0.6,
        width=0.6,
    )

    for barra, valor in zip(barras, valores):
        ax.text(
            barra.get_x() + barra.get_width() / 2,
            barra.get_height() + 0.01,
            f"{valor:.4f}",
            ha="center",
            va="bottom",
            fontsize=9,
        )

    ax.set_ylim(0, 1.08)
    ax.set_ylabel(nombre_metrica.capitalize())
    ax.set_title(titulo)
    plt.xticks(rotation=15, ha="right")
    plt.tight_layout()

    ruta_salida = f"{CARPETA_SALIDA}/{nombre_archivo}.pdf"
    plt.savefig(ruta_salida, bbox_inches="tight")
    plt.close(fig)
    print(f"Guardado: {ruta_salida}")


# =============================================================
# GENERAR LOS 4 GRÁFICOS
# =============================================================
if __name__ == "__main__":
    # Crea la carpeta 'images' si no existe (evita el FileNotFoundError)
    os.makedirs(CARPETA_SALIDA, exist_ok=True)

    graficar_metrica(metricas, "accuracy", "Model Comparison - Accuracy", "est_accuracy")
    graficar_metrica(metricas, "precision", "Model Comparison - Precision", "est_precision")
    graficar_metrica(metricas, "recall", "Model Comparison - Recall", "est_Recall")
    graficar_metrica(metricas, "f1", "Model Comparison - F1-Score", "est_F1_SCORE")

    print("\n¡Listo! Los 4 PDF están en la carpeta 'images/'.")
    print("Súbelos a Overleaf y actualiza tus \\includegraphics a extensión .pdf")