"""Regression tests for deterministic, scoped coding-agent generation."""
import importlib.util
import json
import subprocess
import tempfile
import unittest
from pathlib import Path

SCRIPT = Path(__file__).resolve().parents[1] / 'sync-agent-assets.py'
spec = importlib.util.spec_from_file_location('sync_agent_assets', SCRIPT)
sync = importlib.util.module_from_spec(spec)
spec.loader.exec_module(sync)


class AgentAssetsTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        for folder in ('instructions', 'skills/demo/references', 'agents', 'prompts'):
            (self.root / '.ai' / folder).mkdir(parents=True)
        (self.root / '.ai/project.md').write_text('# Project\n', encoding='utf-8')
        (self.root / '.ai/project-reference.md').write_text('# Reference\n', encoding='utf-8')
        (self.root / '.ai/instructions/csharp.instructions.md').write_text("---\napplyTo: '**/*.cs'\ndescription: C sharp\n---\nUse C#.\n", encoding='utf-8')
        (self.root / '.ai/skills/demo/SKILL.md').write_text('---\nname: demo\ndescription: Demo skill\n---\nRead references/demo.md\n', encoding='utf-8')
        (self.root / '.ai/skills/demo/references/demo.md').write_text('Bundled reference\n', encoding='utf-8')
        (self.root / '.ai/agents/Expert.agent.md').write_text('---\nname: Expert\ndescription: |\n  Expert role\n  for tests\ntools: [edit/editFiles]\nmodel: unavailable\n---\nRead .github/agents/Expert.agent.md\n', encoding='utf-8')

    def test_deterministic_and_check_detects_drift(self):
        sync.sync(self.root, False)
        self.assertEqual(sync.sync(self.root, True), 0)
        self.assertEqual(sync.generate(self.root), sync.generate(self.root))
        (self.root / 'CLAUDE.md').write_text('drift', encoding='utf-8')
        self.assertEqual(sync.sync(self.root, True), 1)

    def test_native_adapters_and_rebased_profiles(self):
        output = sync.generate(self.root)
        claude = output['.claude/agents/expert.md'].decode()
        self.assertIn('Expert role for tests', claude)
        self.assertNotIn('tools:', claude)
        self.assertNotIn('model:', claude)
        self.assertIn('.claude/agents/expert.md', claude)
        self.assertIn('paths:', output['.claude/rules/csharp.md'].decode())
        self.assertIn('globs:', output['.cursor/rules/csharp.mdc'].decode())
        self.assertIn('.agent/workflows/expert.md', output)
        self.assertIn('.pi/prompts/agent-expert.md', output)

    def test_complete_skill_bundles(self):
        output = sync.generate(self.root)
        for target, base in sync.TARGETS.items():
            base = '.agents' if target == 'pi' else base
            self.assertEqual(output[base + '/skills/demo/references/demo.md'], b'Bundled reference\n')
            self.assertIn('references/demo.md', output[base + '/skills/demo/SKILL.md'].decode())
        self.assertNotIn('.pi/skills/demo/SKILL.md', output)
        self.assertEqual(output['.agents/skills/demo/SKILL.md'], output['.codex/skills/demo/SKILL.md'])

    def test_boundaries_apply_to_copilot_and_scoped_adapters(self):
        output = sync.generate(self.root)
        for name in ('.github/agents/Expert.agent.md', '.github/instructions/csharp.instructions.md',
                     '.claude/rules/csharp.md', '.pi/instructions/csharp.instructions.md'):
            text = output[name].decode()
            self.assertIn('## Runtime boundaries', text)
            self.assertIn('Chishiki-specific rules take precedence', text)
            self.assertIn('Do not delegate unless the user authorizes it', text)
        self.assertIn('tools: [edit/editFiles]', output['.github/agents/Expert.agent.md'].decode())

    def test_copilot_authoring_guides_are_not_native_rules_elsewhere(self):
        path = self.root / '.ai/instructions/agents.instructions.md'
        path.write_text("---\napplyTo: '**/*.agent.md'\n---\nCopilot schema.\n", encoding='utf-8')
        output = sync.generate(self.root)
        self.assertIn('.github/instructions/agents.instructions.md', output)
        self.assertIn('.claude/instructions/agents.instructions.md', output)
        self.assertNotIn('.claude/rules/agents.md', output)
        self.assertNotIn('.cursor/rules/agents.mdc', output)

    def test_case_insensitive_output_collisions_are_rejected(self):
        # Distinct adapter directory names can collide on Windows.
        original = sync.TARGETS
        sync.TARGETS = {'one': '.same', 'two': '.SAME'}
        try:
            with self.assertRaisesRegex(ValueError, 'Duplicate output'):
                sync.generate(self.root)
        finally:
            sync.TARGETS = original

    def test_unsupported_scope_metadata_is_rejected(self):
        path = self.root / '.ai/instructions/csharp.instructions.md'
        path.write_text("---\napplyTo: ['*']\n---\nExample.\n", encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'comma-separated scalar'):
            sync.generate(self.root)

    def test_repository_opt_in_scopes_and_boundaries(self):
        root = SCRIPT.parent.parent
        expected = {
            'dotnet-framework': '**/legacy/**/*.csproj, **/legacy/**/*.cs',
            'markdown-content-creation': '**/blog/**/*.md, **/posts/**/*.md',
            'memory-bank': '**/memory-bank/**/*.md',
            'spec-driven-workflow-v1': '**/specs/**/*.md',
        }
        for stem, scope in expected.items():
            path = root / '.ai/instructions' / (stem + '.instructions.md')
            meta, _ = sync.split_frontmatter(path.read_text(encoding='utf-8-sig'))
            self.assertEqual(sync.field(meta, 'applyTo'), scope)
        rules = (root / '.ai/project.md').read_text(encoding='utf-8-sig')
        self.assertIn('## Instruction conflict resolution', rules)
        self.assertIn('Direct execution is the default', rules)

    def test_shared_skill_bridge_rebases_runtime_references(self):
        path = self.root / '.ai/skills/demo/SKILL.md'
        path.write_text(path.read_text() + '\nRead .github/skills/demo/references/demo.md and '
                        '.github/instructions/csharp.instructions.md\n', encoding='utf-8')
        output = sync.generate(self.root)
        bridge = output['.agents/skills/demo/SKILL.md'].decode()
        self.assertIn('.agents/skills/demo/references/demo.md', bridge)
        self.assertIn('.ai/instructions/csharp.instructions.md', bridge)
        self.assertNotIn('.codex/', bridge)

    def test_removes_only_obsolete_managed_files(self):
        sync.sync(self.root, False)
        local = self.root / '.claude/agents/local.md'
        local.write_text('user-owned', encoding='utf-8')
        (self.root / '.ai/agents/Expert.agent.md').unlink()
        sync.sync(self.root, False)
        self.assertFalse((self.root / '.claude/agents/expert.md').exists())
        self.assertTrue(local.exists())

    def test_crlf_is_not_drift(self):
        sync.sync(self.root, False)
        path = self.root / 'AGENTS.md'
        path.write_bytes(path.read_bytes().replace(b'\n', b'\r\n'))
        self.assertEqual(sync.sync(self.root, True), 0)

    def test_staged_snapshot_does_not_use_unstaged_sources(self):
        sync.sync(self.root, False)
        (self.root / 'scripts').mkdir()
        (self.root / 'scripts/sync-agent-assets.py').write_bytes(SCRIPT.read_bytes())
        def git(*args):
            return subprocess.check_output(['git', *args], cwd=self.root, stderr=subprocess.STDOUT)
        git('init', '-q')
        git('add', '.')
        original_root = sync.ROOT
        sync.ROOT = self.root
        try:
            (self.root / '.ai/project.md').write_text('# Unstaged changes\n', encoding='utf-8')
            self.assertEqual(sync.check_index(), 0)
            git('add', '.ai/project.md')
            self.assertEqual(sync.check_index(), 1)
        finally:
            sync.ROOT = original_root


if __name__ == '__main__':
    unittest.main()
