# The ten generals are the Lumins (Zak, Dec 31 2026): an elite order, each entrusted with keeping one of the ten truths, under General Aldric, the knight's father. "General" is his alone.
# Puts the name through every word the player reads (strings in the scripts and builders, the story, the villages). Safe to run again, and run it after any of the exporters here,
# which bring the old title back from the browser game. Keys ("general": ...) and names in the code stay as they were.
import re, glob, os
root = os.path.abspath(os.path.dirname(os.path.abspath(__file__)) + '/../..') + '/'
TEN = 'Aiden|Miriam|Caleb|Deborah|Josiah|Lydia|Gideon|Ruth|Samuel|Michael'
def words(t):
    t = re.sub(r'\bGeneral (' + TEN + r')\b', r'Lumin \1', t); t = t.replace(', GENERAL OF ', ', LUMIN OF ').replace("A General's Lamp", "A Lumin's Lamp").replace("'How General'", "'How Lumin'").replace("The General's Fire Banner", "The Lumin's Fire Banner")
    t = re.sub(r'\b([Tt]he|every) [Gg]eneral\b(?! (Aldric|Epistles|stor))', r'\1 Lumin', t)
    return re.sub(r'\b([Tt]he|[Tt]en|nine more|All ten) generals\b', r'\1 Lumins', t)
if __name__ == '__main__':
    keep = ('Painted.cs', 'People.cs', 'LuminarLetters.cs')
    for p in glob.glob(root + 'Assets/Luminar/**/*.cs', recursive=True):
        if p.endswith(keep): continue
        s = open(p, encoding='utf-8').read(); n = '\n'.join(l if l.lstrip().startswith('//') else re.sub(r'"(?:[^"\\]|\\.)*"', lambda m: words(m.group(0)), l) for l in s.split('\n'))
        if n != s: open(p, 'w', encoding='utf-8').write(n); print(os.path.relpath(p, root))
    for p in glob.glob(root + 'Assets/Luminar/**/*.json', recursive=True) + glob.glob(root + 'Tools/world/villages/*.json') + glob.glob(root + 'Tools/world/villages/*.py') + [root + 'Tools/story/export_story.py', root + 'Tools/story/books/aiden.js']:
        s = open(p, encoding='utf-8').read(); n = words(s)
        if n != s: open(p, 'w', encoding='utf-8').write(n); print(os.path.relpath(p, root))
