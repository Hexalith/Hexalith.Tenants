"""Check retained policy bytes without launching the live Dapr qualification."""

import ast
import hashlib
import http.client
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
import ssl
import subprocess
import tempfile
import threading
import types
import unittest


ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / 'tests/integration/qualify-dapr-read-retries.py'


class DaprReadPolicyEvidenceTests(unittest.TestCase):
    def test_normal_and_retry_mutation_reports_reconstruct_the_exact_loaded_policy(self):
        tree = ast.parse(SCRIPT.read_text())
        report = next(node for node in ast.walk(tree) if isinstance(node, ast.Assign)
                      and any(isinstance(target, ast.Name) and target.id == 'report' for target in node.targets))
        code = compile(ast.Module(body=[report], type_ignores=[]), str(SCRIPT), 'exec')
        for mutation in (False, True):
            with self.subTest(mutation=mutation):
                policy = ('# café\r\nendpoints:\r\n  tenants-api-random-qualification-id:\r\n'
                          f'    maxRetries: {3 if mutation else 0}\r\n').encode()
                scope = {'hashlib': hashlib, 'version': '1.18.7',
                         'args': types.SimpleNamespace(mutate_retries=mutation),
                         'original_results': 13, 'namespace': 'isolated-qualification',
                         'original': 'public ACL', 'original_resiliency': b'original policy',
                         'loaded_resiliency': policy, 'results': [], 'counts': {},
                         'private_key': 'must-not-appear-in-the-report'}
                exec(code, scope)
                serialized = json.dumps(scope['report'])
                retained = json.loads(serialized)
                reconstructed = retained['loadedResiliencyPolicy'].encode('utf-8')
                self.assertEqual(reconstructed, policy)
                self.assertEqual(hashlib.sha256(reconstructed).hexdigest(), retained['loadedResiliencySha256'])
                self.assertNotIn(scope['private_key'], serialized)
                self.assertEqual(retained['originalControlCount'], 13)
                self.assertEqual(retained['mutation'], mutation)

    def test_backend_https_server_enforces_tls_1_2_minimum(self):
        tree = ast.parse(SCRIPT.read_text(encoding='utf-8'))
        tls_stmts = None
        for node in ast.walk(tree):
            for attr in ('body', 'orelse', 'finalbody'):
                stmts = getattr(node, attr, None)
                if not isinstance(stmts, list):
                    continue
                start = next(
                    (idx for idx, stmt in enumerate(stmts)
                     if isinstance(stmt, ast.Assign)
                     and any(isinstance(t, ast.Name) and t.id == 'sslctx' for t in stmt.targets)),
                    None,
                )
                if start is None:
                    continue
                end = next(
                    (idx for idx in range(start + 1, len(stmts))
                     if 'wrap_socket' in ast.unparse(stmts[idx])),
                    None,
                )
                if end is not None:
                    tls_stmts = stmts[start:end + 1]
                    break
            if tls_stmts is not None:
                break
        self.assertIsNotNone(tls_stmts, 'Could not locate sslctx server configuration in qualify-dapr-read-retries.py')
        code = compile(ast.Module(body=tls_stmts, type_ignores=[]), str(SCRIPT), 'exec')

        class HealthHandler(BaseHTTPRequestHandler):
            def do_GET(self):
                self.send_response(200)
                self.end_headers()
                self.wfile.write(b'ok')

            def log_message(self, format, *args):
                return

        with tempfile.TemporaryDirectory(prefix='tenants-dapr-tls-check-') as tmp:
            root = Path(tmp)
            subprocess.run(
                [
                    'openssl', 'req', '-x509', '-newkey', 'rsa:2048',
                    '-keyout', str(root / 'app.key'), '-out', str(root / 'app.crt'),
                    '-days', '1', '-nodes', '-subj', '/CN=localhost',
                    '-addext', 'subjectAltName=IP:127.0.0.1,DNS:localhost',
                ],
                stdout=subprocess.DEVNULL,
                stderr=subprocess.DEVNULL,
                check=True,
            )
            backend = ThreadingHTTPServer(('127.0.0.1', 0), HealthHandler)
            thread = None
            try:
                scope = {'ssl': ssl, 'ROOT': root, 'backend': backend}
                exec(code, scope)
                sslctx = scope['sslctx']
                self.assertEqual(sslctx.protocol, ssl.PROTOCOL_TLS_SERVER)
                self.assertNotEqual(sslctx.minimum_version, ssl.TLSVersion.MINIMUM_SUPPORTED)
                self.assertGreaterEqual(sslctx.minimum_version, ssl.TLSVersion.TLSv1_2)

                server_thread = threading.Thread(target=backend.serve_forever, daemon=True)
                server_thread.start()
                thread = server_thread
                client_ctx = ssl.create_default_context(cafile=str(root / 'app.crt'))
                client_ctx.minimum_version = ssl.TLSVersion.TLSv1_2
                conn = http.client.HTTPSConnection('127.0.0.1', backend.server_port, context=client_ctx, timeout=5)
                try:
                    conn.connect()
                    negotiated = conn.sock.version()
                    conn.request('GET', '/healthz')
                    response = conn.getresponse()
                    body = response.read()
                finally:
                    conn.close()
                self.assertEqual(response.status, 200)
                self.assertEqual(body, b'ok')
                self.assertIn(negotiated, ('TLSv1.2', 'TLSv1.3'))
            finally:
                if thread is not None:
                    backend.shutdown()
                    thread.join(timeout=5)
                backend.server_close()


if __name__ == '__main__':
    unittest.main()
