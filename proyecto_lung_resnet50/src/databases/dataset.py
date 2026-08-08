"""
Manejo de datos: transformaciones, DataLoaders y utilidad de split.
"""

import os
import shutil
import random
from collections import Counter

from torchvision import datasets, transforms
from torch.utils.data import DataLoader

from src.constants.config import (
    DATA_DIR,
    IMG_SIZE,
    BATCH_SIZE,
    NUM_WORKERS,
    IMAGENET_MEAN,
    IMAGENET_STD,
    SEED,
)


def get_transforms():
    """Transformaciones de entrenamiento (con augmentación) y de validación/test."""
    train_transforms = transforms.Compose(
        [
            transforms.Resize((IMG_SIZE, IMG_SIZE)),
            transforms.RandomHorizontalFlip(p=0.5),
            transforms.RandomVerticalFlip(
                p=0.3
            ),  # tejido histopatológico: no tiene orientación fija
            transforms.RandomRotation(15),
            transforms.ColorJitter(brightness=0.15, contrast=0.15, saturation=0.1),
            transforms.ToTensor(),
            transforms.Normalize(IMAGENET_MEAN, IMAGENET_STD),
        ]
    )

    eval_transforms = transforms.Compose(
        [
            transforms.Resize((IMG_SIZE, IMG_SIZE)),
            transforms.ToTensor(),
            transforms.Normalize(IMAGENET_MEAN, IMAGENET_STD),
        ]
    )

    return train_transforms, eval_transforms


def get_dataloaders(data_dir: str = DATA_DIR):
    """
    Espera data_dir/train, data_dir/val, data_dir/test,
    cada uno con subcarpetas: adenocarcinoma/ benign/ squamous_cell_carcinoma/
    """
    train_tf, eval_tf = get_transforms()

    train_dataset = datasets.ImageFolder(
        os.path.join(data_dir, "train"), transform=train_tf
    )
    val_dataset = datasets.ImageFolder(os.path.join(data_dir, "val"), transform=eval_tf)
    test_dataset = datasets.ImageFolder(
        os.path.join(data_dir, "test"), transform=eval_tf
    )

    # Aviso si el mapeo de clases no coincide con el orden esperado
    print(f"Mapeo de clases detectado por ImageFolder: {train_dataset.class_to_idx}")

    train_loader = DataLoader(
        train_dataset,
        batch_size=BATCH_SIZE,
        shuffle=True,
        num_workers=NUM_WORKERS,
        pin_memory=True,
    )
    val_loader = DataLoader(
        val_dataset,
        batch_size=BATCH_SIZE,
        shuffle=False,
        num_workers=NUM_WORKERS,
        pin_memory=True,
    )
    test_loader = DataLoader(
        test_dataset,
        batch_size=BATCH_SIZE,
        shuffle=False,
        num_workers=NUM_WORKERS,
        pin_memory=True,
    )

    return {
        "train": train_loader,
        "val": val_loader,
        "test": test_loader,
    }, train_dataset.class_to_idx


def split_dataset(
    source_dir: str, dest_dir: str, train_ratio: float = 0.7, val_ratio: float = 0.15
):
    """
    Utilidad opcional: si tus imágenes están todas juntas por clase, ej:

        source_dir/adenocarcinoma/*.png
        source_dir/benign/*.png
        source_dir/squamous_cell_carcinoma/*.png

    esto las copia divididas en train/val/test dentro de dest_dir,
    manteniendo la proporción por clase y evitando contaminación entre particiones.
    """
    if not os.path.isdir(source_dir):
        raise FileNotFoundError(f"No existe el directorio fuente: {source_dir}")

    if not 0 < train_ratio < 1 or not 0 < val_ratio < 1:
        raise ValueError("train_ratio y val_ratio deben estar entre 0 y 1")

    random.seed(SEED)
    classes = [
        d for d in os.listdir(source_dir) if os.path.isdir(os.path.join(source_dir, d))
    ]

    for cls in classes:
        cls_path = os.path.join(source_dir, cls)
        images = [
            f
            for f in os.listdir(cls_path)
            if f.lower().endswith((".png", ".jpg", ".jpeg", ".tif", ".tiff"))
        ]
        random.shuffle(images)

        if not images:
            print(f"[{cls}] no hay imágenes para dividir")
            continue

        n_total = len(images)
        n_train = int(n_total * train_ratio)
        n_val = int(n_total * val_ratio)
        n_test = n_total - n_train - n_val

        if n_test <= 0:
            raise ValueError(
                f"No se puede crear un split válido para {cls}: {n_total} imágenes"
            )

        splits = {
            "train": images[:n_train],
            "val": images[n_train : n_train + n_val],
            "test": images[n_train + n_val :],
        }

        for split_name, files in splits.items():
            out_dir = os.path.join(dest_dir, split_name, cls)
            os.makedirs(out_dir, exist_ok=True)
            for existing_file in os.listdir(out_dir):
                if existing_file.lower().endswith(
                    (".png", ".jpg", ".jpeg", ".tif", ".tiff")
                ):
                    os.remove(os.path.join(out_dir, existing_file))
            for f in files:
                shutil.copy2(os.path.join(cls_path, f), os.path.join(out_dir, f))

        print(
            f"[{cls}] total={n_total} -> train={len(splits['train'])} "
            f"val={len(splits['val'])} test={len(splits['test'])}"
        )

    print(f"\nSplit completado en: {dest_dir}")
