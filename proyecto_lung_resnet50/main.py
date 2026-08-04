"""
Punto de entrada: carga datos, entrena ResNet-50, evalúa y genera Grad-CAM
de ejemplo sobre imágenes del set de test.

Uso:
    python main.py
"""
import os
import glob

import torch

from src.constants.config import DATA_DIR, MODEL_PATH, CLASS_NAMES, SEED
from src.databases.dataset import get_dataloaders
from src.services.model_service import build_model
from src.services.train_service import train_model, evaluate_model
from src.services.gradcam_service import explain_image
from src.databases.dataset import split_dataset


def set_seed(seed=SEED):
    import random
    import numpy as np
    random.seed(seed)
    np.random.seed(seed)
    torch.manual_seed(seed)
    torch.cuda.manual_seed_all(seed)


def main():

    split_dataset(
        source_dir="src/mis_imagenes",   # tu carpeta con adenocarcinoma/, benign/, squamous_cell_carcinoma/
        dest_dir="data"              # esto crea data/train, data/val, data/test automáticamente
    )


    set_seed()

    print("Cargando datos desde:", DATA_DIR)
    dataloaders, class_to_idx = get_dataloaders()

    print("Construyendo modelo ResNet-50...")
    model = build_model(freeze_backbone=True)

    print("Iniciando entrenamiento...")
    model, history = train_model(model, dataloaders, class_to_idx)

    print("\nEvaluando en el set de test...")
    evaluate_model(model, dataloaders["test"])

    print("\nGenerando Grad-CAM de ejemplo para una imagen por clase...")
    for cls in CLASS_NAMES:
        sample_dir = os.path.join(DATA_DIR, "test", cls)
        images = glob.glob(os.path.join(sample_dir, "*"))
        if images:
            explain_image(model, images[0], save_name=f"ejemplo_{cls}")

    print("\nListo. Revisa la carpeta 'output/' para pesos, métricas y Grad-CAM.")


if __name__ == "__main__":
    main()
