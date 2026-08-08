import unittest
import numpy as np

from src.services.train_service import summarize_evaluation_metrics


class EvaluationMetricsTests(unittest.TestCase):
    def test_summarize_evaluation_metrics_returns_expected_values(self):
        y_true = [0, 1, 2, 0, 1, 2]
        y_pred = [0, 1, 2, 0, 1, 2]
        probs = np.eye(3)[y_true]

        metrics = summarize_evaluation_metrics(y_true, y_pred, probs, ["adenocarcinoma", "benign", "squamous_cell_carcinoma"])

        self.assertAlmostEqual(metrics["accuracy"], 1.0)
        self.assertAlmostEqual(metrics["balanced_accuracy"], 1.0)
        self.assertAlmostEqual(metrics["macro_f1"], 1.0)
        self.assertAlmostEqual(metrics["roc_auc"], 1.0)
        self.assertIn("adenocarcinoma", metrics["per_class"])


if __name__ == "__main__":
    unittest.main()
