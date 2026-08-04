"""
Configuración centralizada del proyecto.
Ajusta DATA_DIR a la ruta real donde tienes tus imágenes.
"""
import os
import torch

# ---------------------------------------------------------------------------
# RUTAS
# ---------------------------------------------------------------------------
BASE_DIR = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

# Carpeta con las imágenes ya divididas en train/val/test
DATA_DIR = os.path.join(BASE_DIR, "data")

# Carpeta de salida (pesos del modelo, gráficas, Grad-CAM, métricas)
OUTPUT_DIR = os.path.join(BASE_DIR, "output")
MODEL_PATH = os.path.join(OUTPUT_DIR, "resnet50_lung_best.pth")
GRADCAM_DIR = os.path.join(OUTPUT_DIR, "gradcam")
METRICS_DIR = os.path.join(OUTPUT_DIR, "metrics")

for d in [OUTPUT_DIR, GRADCAM_DIR, METRICS_DIR]:
    os.makedirs(d, exist_ok=True)

# ---------------------------------------------------------------------------
# CLASES
# ---------------------------------------------------------------------------
# El orden debe coincidir con el orden alfabético que usa ImageFolder,
# pero lo dejamos explícito para no depender de eso en Grad-CAM/reportes.
CLASS_NAMES = ["adenocarcinoma", "benign", "squamous_cell_carcinoma"]
NUM_CLASSES = len(CLASS_NAMES)

# ---------------------------------------------------------------------------
# HIPERPARÁMETROS
# ---------------------------------------------------------------------------
IMG_SIZE = 224          # Tamaño de entrada estándar de ResNet-50
BATCH_SIZE = 32
NUM_EPOCHS = 25
LEARNING_RATE = 1e-4
WEIGHT_DECAY = 1e-5

# Fine-tuning progresivo: cuántas épocas entrenar solo la cabeza (fc)
# antes de descongelar el resto de la red.
FREEZE_EPOCHS = 5

NUM_WORKERS = 4
SEED = 42

DEVICE = torch.device("cuda" if torch.cuda.is_available() else "cpu")

# Normalización estándar de ImageNet (ResNet-50 fue preentrenada con esto)
IMAGENET_MEAN = [0.485, 0.456, 0.406]
IMAGENET_STD = [0.229, 0.224, 0.225]
