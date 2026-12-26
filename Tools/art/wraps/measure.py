# First step: finds him in every picture (arm line, soles, scale) and lays the helmet close-ups over the body. Writes fr.pkl beside this, which build.py reads
from meas import *; import pickle
FR={}
for i in range(len(KEYS)): FR[i]=frames(i); print(KEYS[i],FR[i]['q'])
pickle.dump(FR,open('fr.pkl','wb'))
